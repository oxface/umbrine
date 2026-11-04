using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Criteria.Authoring;

/// <summary>Adopts observed criterion suggestions inside the caller's transaction, including criterion audit.</summary>
/// <remarks>Flushes without committing. Callers commit links, native stores and business changes together.</remarks>
internal sealed class CriterionSuggestionApplication(
    HiringDbContext db,
    HiringDefinitionLocks definitionLocks,
    CriterionAudit audit,
    CriterionAuthorization authorization,
    TimeProvider clock
)
{
    internal async Task<IReadOnlyList<CriterionSuggestion>> ApplyAsync(
        IReadOnlyList<CriterionSuggestion> suggestions,
        ObservedCriterionReferences observed,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Criterion adoption requires a transaction.");
        observed.ValidateObservedReferences(suggestions);
        if (suggestions.Any(x => x.Action != CriterionSuggestionAction.Reuse))
            await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        else
            await authorization.EnsureCanViewCriteriaAsync(cancellationToken);
        // Lock in a stable order. Recheck even unchanged reuse: a selected draft may have changed.
        var targets = new Dictionary<string, AssessmentCriterion>(StringComparer.Ordinal);
        foreach (
            var item in suggestions
                .Where(x => x.CriterionSlug is not null)
                .OrderBy(x => x.CriterionSlug, StringComparer.Ordinal)
        )
        {
            var target = await definitionLocks.GetCriterionForUpdateAsync(
                item.CriterionSlug!,
                cancellationToken
            );
            target.EnsureVersionMatches(item.ExpectedVersion!.Value);
            targets.Add(target.Slug, target);
        }

        var applied = new List<CriterionSuggestion>();
        foreach (var item in suggestions)
        {
            AssessmentCriterion target;
            int number;
            switch (item.Action)
            {
                case CriterionSuggestionAction.Create:
                    target = AssessmentCriterion.Create(db.RequiredOrganization, clock.GetUtcNow());
                    var created = CriterionRevisionRow.Create(target, 1, item.Content!, "");
                    db.Criteria.Add(target);
                    db.Revisions.Add(created);
                    audit.StageRevisionChange(
                        target,
                        "criterion.proposal-applied",
                        created,
                        conversationId
                    );
                    number = 1;
                    break;
                case CriterionSuggestionAction.Revise:
                    target = targets[item.CriterionSlug!];
                    var source = await db.Revisions.SingleAsync(
                        x => x.CriterionId == target.Id && x.Number == item.Revision,
                        cancellationToken
                    );
                    CriterionRevisionRow revision;
                    if (source.IsPublished)
                    {
                        if (
                            target.PublishedNumber != item.Revision
                            || target.DraftNumber is not null
                        )
                            throw new HiringConflictException();
                        revision = target.Revise(source, source.ToDraft());
                        db.Revisions.Add(revision);
                    }
                    else
                    {
                        if (
                            item.ChangeIntent != CriterionChangeIntent.Extend
                            || target.DraftNumber != item.Revision
                        )
                            throw new HiringConflictException();
                        revision = source;
                    }

                    target.Save(revision, item.Content!, revision.Context);
                    audit.StageRevisionChange(
                        target,
                        "criterion.proposal-applied",
                        revision,
                        conversationId
                    );
                    number = revision.Number;
                    break;
                default:
                    target = targets[item.CriterionSlug!];
                    number = item.Revision!.Value;
                    break;
            }

            applied.Add(
                item with
                {
                    Action = CriterionSuggestionAction.Reuse,
                    CriterionSlug = target.Slug,
                    Revision = number,
                    ExpectedVersion = target.Version,
                    Content = null,
                    ChangeIntent =
                        item.Action == CriterionSuggestionAction.Reuse ? item.ChangeIntent : null,
                }
            );
        }

        // Flush inside the same transaction so the normal exact-reference selection can resolve
        // newly created revisions. Any subsequent error rolls back business and native stores.
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }

        return applied;
    }
}

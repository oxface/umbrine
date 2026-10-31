using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

// Participates in the conversation caller's transaction; never commits independently.
internal sealed class OpeningTypeProposalApplication(
    HiringDbContext db,
    IOpeningTypeAuthoring authoring,
    CriterionAudit audit,
    CriterionAuthorization authorization,
    TimeProvider clock
)
{
    internal async Task<OpeningTypeProposalApplicationResult> ApplyAsync(
        OpeningTypeAuthoringTarget authoringTarget,
        OpeningTypeConversationRow conversation,
        CancellationToken cancellationToken
    )
    {
        try
        {
            return await ApplyProposalWithinTransactionAsync(
                authoringTarget,
                conversation,
                cancellationToken
            );
        }
        catch (Exception error)
            when (error is DbUpdateConcurrencyException
                || error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable }
            )
        {
            throw new HiringConflictException();
        }
    }

    private async Task<OpeningTypeProposalApplicationResult> ApplyProposalWithinTransactionAsync(
        OpeningTypeAuthoringTarget authoringTarget,
        OpeningTypeConversationRow conversation,
        CancellationToken cancellationToken
    )
    {
        var proposal = JsonSerializer.Deserialize<OpeningTypeProposal>(conversation.ProposalJson!)!;
        var observedReferences = new ObservedCriterionReferences(conversation.CatalogueJson);
        observedReferences.ValidateObservedReferences(proposal);
        if (proposal.Criteria.Any(x => x.Action != CriterionSuggestionAction.Reuse))
            await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        else
            await authorization.EnsureCanViewCriteriaAsync(cancellationToken);

        // Lock in a stable order. Recheck even unchanged reuse: a selected draft may have changed.
        var targets = new Dictionary<string, AssessmentCriterion>(StringComparer.Ordinal);
        foreach (
            var item in proposal
                .Criteria.Where(x => x.CriterionSlug is not null)
                .OrderBy(x => x.CriterionSlug, StringComparer.Ordinal)
        )
        {
            var target =
                await db
                    .Criteria.FromSqlInterpolated(
                        $"SELECT * FROM hiring.criteria WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Slug\" = {item.CriterionSlug} FOR UPDATE NOWAIT"
                    )
                    .SingleOrDefaultAsync(cancellationToken)
                ?? throw new HiringConflictException();
            await db.Entry(target).ReloadAsync(cancellationToken);
            target.EnsureVersionMatches(item.ExpectedVersion!.Value);
            targets.Add(target.Slug, target);
        }

        var applied = new List<CriterionSuggestion>();
        foreach (var item in proposal.Criteria)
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
                        conversation.Id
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
                        revision = target.Revise(source);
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
                        conversation.Id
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
        await db.SaveChangesAsync(cancellationToken);
        var references = applied
            .Select(x => new OpeningTypeCriterionReference(x.CriterionSlug!, x.Revision!.Value))
            .ToArray();
        var detail = await authoring.ApplyProposalAsync(
            authoringTarget,
            proposal,
            references,
            conversation.Id,
            cancellationToken
        );
        return new(detail, proposal with { Criteria = applied });
    }
}

internal sealed record OpeningTypeProposalApplicationResult(
    OpeningTypeDetail OpeningType,
    OpeningTypeProposal Proposal
);

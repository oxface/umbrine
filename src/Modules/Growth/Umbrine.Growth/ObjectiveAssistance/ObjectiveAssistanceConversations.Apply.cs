using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.ObjectiveReviews;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.ObjectiveAssistance;

internal sealed partial class ObjectiveAssistanceConversations
{
    private async Task<ObjectiveAssistanceApplication> ApplyAsync(
        RoadmapObjective objective,
        Guid conversationId,
        ApplyObjectiveAssistance request,
        CancellationToken cancellationToken
    )
    {
        if (
            request.Fields is null
            || request.Fields.Count != request.Fields.Distinct().Count()
            || request.Fields.Any(x => !Enum.IsDefined(x))
            || request.Fields.Count == 0 && !request.AttachCoverage
        )
            throw new GrowthValidationException("growth.assistance.selection-invalid");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(
            objective.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        objective = await ObjectiveWriteLock.AcquireAsync(db, objective, cancellationToken);
        await ReauthorizeAsync(row, objective.Slug, cancellationToken);
        if (!await sources.CanGenerateAsync(objective, row.Kind, cancellationToken))
            throw new GrowthConflictException();
        var input = await sources.CaptureAsync(objective, row.Kind, "", cancellationToken);
        if (
            row.SourceKey != request.SourceKey
            || input.SourceKey() != row.SourceKey
            || row.Proposal is null
        )
            throw new GrowthConflictException();
        var proposal = row.Proposal.ToDetail();
        ObjectiveAssistanceAgent.Validate(proposal, input);
        if (row.Kind == ObjectiveAssistanceKind.Objective)
        {
            if (
                request.AttachCoverage
                || request.Fields.Contains(ObjectiveAssistanceField.Narrative)
            )
                throw new GrowthValidationException("growth.assistance.selection-invalid");
            var plan = proposal.Objective!;
            var current = objective.ToDetail().Content;
            var next = current with
            {
                Title = request.Fields.Contains(ObjectiveAssistanceField.Title)
                    ? plan.Title
                    : current.Title,
                Activities = request.Fields.Contains(ObjectiveAssistanceField.Activities)
                    ? plan.Activities
                    : current.Activities,
                EvidenceExpectations = request.Fields.Contains(
                    ObjectiveAssistanceField.EvidenceExpectations
                )
                    ? plan.EvidenceExpectations
                    : current.EvidenceExpectations,
                DueOn = request.Fields.Contains(ObjectiveAssistanceField.Deadline)
                    ? plan.DueOn
                    : current.DueOn,
                Requirements = request.Fields.Contains(ObjectiveAssistanceField.Requirements)
                    ? plan.Requirements
                    : current.Requirements,
            };
            RoadmapRules.ValidateObjective(next);
            var before = ObjectiveWriteLock.Scope(objective);
            objective.Save(next, objective.Version);
            var review = await ObjectiveWriteLock.ReviewAsync(db, objective.Id, cancellationToken);
            if (
                review is not null
                && !ObjectiveWriteLock.SameScope(before, ObjectiveWriteLock.Scope(objective))
            )
                review.InvalidateScope();
            audit.Stage(
                "roadmap-objective",
                objective.Id,
                objective.Version,
                "roadmap-objective.assistance-applied",
                new
                {
                    ConversationId = row.Id,
                    Fields = request.Fields,
                    Objective = objective.ToDetail(),
                }
            );
        }
        else
        {
            if (request.Fields.Any(x => x != ObjectiveAssistanceField.Narrative))
                throw new GrowthValidationException("growth.assistance.selection-invalid");
            if (
                request.Fields.Contains(ObjectiveAssistanceField.Narrative)
                && row.Kind == ObjectiveAssistanceKind.Completion
            )
            {
                var draft = await db.ObjectiveClaimDrafts.SingleOrDefaultAsync(
                    x => x.ObjectiveId == objective.Id,
                    cancellationToken
                );
                if (draft is not null)
                    await db.Entry(draft).ReloadAsync(cancellationToken);
                if ((draft?.Version ?? 0) != input.DraftVersion)
                    throw new GrowthConflictException();
                if (draft is null)
                {
                    draft = new()
                    {
                        OrganizationId = db.RequiredOrganization,
                        ObjectiveId = objective.Id,
                    };
                    db.ObjectiveClaimDrafts.Add(draft);
                }

                draft.Description = proposal.Narrative;
                draft.Version++;
                audit.Stage(
                    "objective-claim-draft",
                    objective.Id,
                    draft.Version,
                    "objective-claim-draft.assistance-applied",
                    new { ConversationId = row.Id, Draft = draft.ToDetail() }
                );
            }

            if (request.AttachCoverage)
            {
                var promptVersion = await Transcript(row)
                    .GetRequiredProposalPromptVersionAsync(cancellationToken);
                var now = clock.GetUtcNow();
                var id = Guid.CreateVersion7(now);
                var result = new AppliedObjectiveAssistance(
                    id,
                    row.Kind,
                    row.SourceKey,
                    false,
                    now,
                    await sources.ActorAsync(cancellationToken),
                    input.Requirements,
                    proposal with
                    {
                        Narrative = "",
                    },
                    input.Source,
                    row.Deployment,
                    promptVersion
                );
                db.ObjectiveAssistanceResults.Add(
                    new()
                    {
                        OrganizationId = db.RequiredOrganization,
                        Id = id,
                        ObjectiveId = objective.Id,
                        Kind = row.Kind,
                        AppliedAt = now,
                        SourceKey = row.SourceKey,
                        Content = JsonSerializer.SerializeToDocument(
                            result,
                            JsonSerializerOptions.Web
                        ),
                    }
                );
                audit.Stage(
                    "roadmap-objective",
                    objective.Id,
                    objective.Version,
                    "objective-coverage.attached",
                    new
                    {
                        ResultId = id,
                        ConversationId = row.Id,
                        row.SourceKey,
                    }
                );
            }
        }

        await runner.RunAsync(row, null, ObjectiveAssistanceDecision.Apply, cancellationToken);
        await FinishAsync(row, "applied", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        // Suggested comments are returned solely to this author's ordinary local decision draft.
        return new(
            await DetailAsync(
                row,
                await ReauthorizeAsync(row, objective.Slug, cancellationToken),
                cancellationToken
            ),
            row.Kind == ObjectiveAssistanceKind.SubmittedClaim
            && request.Fields.Contains(ObjectiveAssistanceField.Narrative)
                ? proposal.Narrative
                : null
        );
    }

    private async Task<IReadOnlyList<AppliedObjectiveAssistance>> ResultsAsync(
        RoadmapObjective objective,
        CancellationToken cancellationToken
    )
    {
        var rows = await db
            .ObjectiveAssistanceResults.AsNoTracking()
            .Where(x => x.ObjectiveId == objective.Id)
            .OrderByDescending(x => x.AppliedAt)
            .ThenByDescending(x => x.Id)
            .ToArrayAsync(cancellationToken);
        var keys = new Dictionary<ObjectiveAssistanceKind, string>();
        var results = new List<AppliedObjectiveAssistance>();
        foreach (var row in rows)
        {
            if (!keys.TryGetValue(row.Kind, out var key))
            {
                key = (
                    await sources.CaptureAsync(objective, row.Kind, "", cancellationToken)
                ).SourceKey();
                keys[row.Kind] = key;
            }

            results.Add(row.Read() with { IsOutdated = row.SourceKey != key });
        }

        return results;
    }
}

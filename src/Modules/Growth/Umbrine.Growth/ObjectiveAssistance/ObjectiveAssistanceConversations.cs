using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Growth.Assistance;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Authoring;

namespace Umbrine.Growth.ObjectiveAssistance;

internal sealed partial class ObjectiveAssistanceConversations(
    GrowthDbContext db,
    ObjectiveAssistanceSources sources,
    ObjectiveAssistanceRunner runner,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    ISharedObjectiveReviews shared,
    GrowthAudit audit,
    TimeProvider clock
) : IMyObjectiveAssistance, IAssignedObjectiveAssistance, ISharedObjectiveAssistance
{
    private async Task<ObjectiveAssistanceStatus> StatusAsync(
        RoadmapObjective objective,
        ObjectiveAssistanceKind kind,
        CancellationToken cancellationToken
    ) =>
        new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken),
            await sources.CanGenerateAsync(objective, kind, cancellationToken)
        );

    private async Task<ObjectiveAssistanceConversation?> LatestAsync(
        RoadmapObjective objective,
        ObjectiveAssistanceKind kind,
        CancellationToken cancellationToken
    )
    {
        var actor = await sources.ActorAsync(cancellationToken);
        var row = await db
            .ObjectiveAssistanceConversations.AsNoTracking()
            .Where(x =>
                x.ObjectiveId == objective.Id
                && x.OwnerId == actor.UserId
                && x.OwnerPersonId == actor.PersonId
                && x.Kind == kind
            )
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : await DetailAsync(row, objective, cancellationToken);
    }

    private async Task<ObjectiveAssistanceConversation> GenerateAsync(
        RoadmapObjective objective,
        ObjectiveAssistanceKind kind,
        GenerateObjectiveAssistance request,
        CancellationToken cancellationToken
    )
    {
        var input = await AdmitTurnAsync(
            objective,
            kind,
            request.Instruction,
            request.ExpectedObjectiveVersion,
            cancellationToken
        );
        var actor = await sources.ActorAsync(cancellationToken);
        var row = new ObjectiveAssistanceConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            ObjectiveId = objective.Id,
            Status = "preparing",
            OwnerId = actor.UserId,
            OwnerPersonId = actor.PersonId,
            Kind = kind,
            SourceKey = input.SourceKey(),
            Requirements = input
                .Requirements.Select(ObjectiveCoverageRequirementData.From)
                .ToList(),
            UpdatedAt = clock.GetUtcNow(),
        };
        // Commit the parent FK insertion before provider execution. Its implicit KEY SHARE lock
        // would otherwise block the ordinary objective FOR UPDATE lock for the entire model turn.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.ObjectiveAssistanceConversations.Add(row);
            await db.SaveChangesAsync(cancellationToken);
            await Transcript(row)
                .AppendAsync(
                    "instruction",
                    request.Instruction,
                    null,
                    clock.GetUtcNow(),
                    cancellationToken
                );
            await preparation.CommitAsync(cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        row = await LockAsync(objective.Id, row.Id, row.Version, cancellationToken, "preparing");
        await ReauthorizeAsync(row, objective.Slug, cancellationToken);
        try
        {
            await runner.RunAsync(row, input, null, cancellationToken);
        }
        catch (Exception error)
            when (error is ObjectiveAssistanceUnavailableException or InferenceAllowanceException)
        {
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            await ReauthorizeAsync(row, objective.Slug, cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            row = await LockAsync(
                objective.Id,
                row.Id,
                row.Version,
                cancellationToken,
                "preparing"
            );
            await FinishAsync(row, "failed", cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }

        row.Status = "review";
        await Transcript(row)
            .AppendAsync(
                "proposal",
                "proposal",
                row.Proposal!.ToDetail(),
                clock.GetUtcNow(),
                cancellationToken
            );
        var current = await ReauthorizeAsync(row, objective.Slug, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DetailAsync(row, current, cancellationToken);
    }

    private async Task<ObjectiveAssistanceConversation> RefineAsync(
        RoadmapObjective objective,
        Guid conversationId,
        RefineObjectiveAssistance request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(
            objective.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        await ReauthorizeAsync(row, objective.Slug, cancellationToken);
        var input = await AdmitTurnAsync(
            objective,
            row.Kind,
            request.Instruction,
            request.ExpectedObjectiveVersion,
            cancellationToken
        );
        if (
            (await Transcript(row).ReadAsync(cancellationToken)).Count(x => x.Role == "user")
            >= AgentHistoryPolicy.MaximumConversationTurns
        )
            throw new GrowthValidationException("growth.assistance.conversation-full");
        await Transcript(row)
            .AppendAsync(
                "instruction",
                request.Instruction,
                null,
                clock.GetUtcNow(),
                cancellationToken
            );

        // Earlier turns and the previous proposal can hold sources outside the current selection.
        var resumes = GrowthRefinementContext.ResumesWorkingHistory(
            row.SourceKey,
            input.SourceKey()
        );
        try
        {
            await runner.RunAsync(
                row,
                input,
                resumes ? ObjectiveAssistanceDecision.Refine : null,
                cancellationToken
            );
        }
        catch (Exception error)
            when (error is ObjectiveAssistanceUnavailableException or InferenceAllowanceException)
        {
            // Roll back provisional checkpoints and the instruction, then record the failed turn
            // without advancing the selected proposal.
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            await ReauthorizeAsync(row, objective.Slug, cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            row = await LockAsync(objective.Id, row.Id, row.Version, cancellationToken);
            row.Version++;
            row.UpdatedAt = clock.GetUtcNow();
            await Transcript(row)
                .AppendAsync(
                    "instruction",
                    request.Instruction,
                    null,
                    row.UpdatedAt,
                    cancellationToken
                );
            await Transcript(row)
                .AppendAsync("activity", "failed", null, row.UpdatedAt, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }

        row.SourceKey = input.SourceKey();
        row.Requirements = input
            .Requirements.Select(ObjectiveCoverageRequirementData.From)
            .ToList();
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await Transcript(row)
            .AppendAsync(
                "proposal",
                "proposal",
                row.Proposal!.ToDetail(),
                clock.GetUtcNow(),
                cancellationToken
            );
        var current = await ReauthorizeAsync(row, objective.Slug, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DetailAsync(row, current, cancellationToken);
    }

    private async Task<ObjectiveAssistanceConversation> DiscardAsync(
        RoadmapObjective objective,
        Guid conversationId,
        long version,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(objective.Id, conversationId, version, cancellationToken);
        await ReauthorizeAsync(row, objective.Slug, cancellationToken);
        // Closing a private conversation remains possible after the objective closes; no business mutation.
        await runner.RunAsync(row, null, ObjectiveAssistanceDecision.Discard, cancellationToken);
        await FinishAsync(row, "discarded", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DetailAsync(row, objective, cancellationToken);
    }

    private async Task<ObjectiveAssistanceInput> AdmitTurnAsync(
        RoadmapObjective objective,
        ObjectiveAssistanceKind kind,
        string instruction,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(instruction) || instruction.Length > 16000)
            throw new GrowthValidationException("growth.assistance.instruction-invalid");
        if (kind != ObjectiveAssistanceKind.SubmittedClaim)
            objective.EnsureVersion(expectedVersion);
        if (!await sources.CanGenerateAsync(objective, kind, cancellationToken))
            throw new GrowthConflictException();
        if (!clients.IsAvailable)
            throw new ObjectiveAssistanceUnavailableException();
        var input = await sources.CaptureAsync(objective, kind, instruction, cancellationToken);
        GrowthDraftRuntime.ValidateInput(input, ObjectiveAssistanceAgent.CreateMessage);

        return input;
    }

    /// <summary>Serializes only this author/person's conversation, never waiting behind another provider turn.</summary>
    /// <remarks>The caller owns the transaction and current objective admission. No parent row lock is taken here.</remarks>
    private async Task<ObjectiveAssistanceConversationRow> LockAsync(
        Guid objectiveId,
        Guid id,
        long version,
        CancellationToken cancellationToken,
        string expectedStatus = "review"
    )
    {
        var actor = await sources.ActorAsync(cancellationToken);
        ObjectiveAssistanceConversationRow row;
        try
        {
            row = await db
                .ObjectiveAssistanceConversations.FromSqlInterpolated(
                    $"SELECT * FROM growth.objective_assistance_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} AND \"ObjectiveId\" = {objectiveId} AND \"OwnerId\" = {actor.UserId} AND \"OwnerPersonId\" = {actor.PersonId} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new GrowthNotFoundException();
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable }
            )
        {
            throw new GrowthConflictException();
        }

        if (row.Version != version || row.Status != expectedStatus)
            throw new GrowthConflictException();
        return row;
    }

    private async Task<RoadmapObjective> ReauthorizeAsync(
        ObjectiveAssistanceConversationRow row,
        string slug,
        CancellationToken cancellationToken
    )
    {
        var actor = await sources.ActorAsync(cancellationToken);
        if (row.OwnerId != actor.UserId || row.OwnerPersonId != actor.PersonId)
            throw new GrowthNotFoundException();
        return row.Kind == ObjectiveAssistanceKind.SubmittedClaim
            ? await sources.AssignedAsync(slug, cancellationToken)
            : await sources.OwnAsync(slug, cancellationToken);
    }

    private async Task<ObjectiveAssistanceConversation> DetailAsync(
        ObjectiveAssistanceConversationRow row,
        RoadmapObjective objective,
        CancellationToken cancellationToken
    )
    {
        var current = await sources.CaptureAsync(objective, row.Kind, "", cancellationToken);
        return new(
            row.Id,
            row.Version,
            row.Kind,
            row.Status,
            row.SourceKey != current.SourceKey(),
            row.SourceKey,
            row.Proposal?.ToDetail(),
            row.Requirements.Select(x => x.ToDetail()).ToArray(),
            await Transcript(row).ReadAsync(cancellationToken)
        );
    }

    private ObjectiveAssistanceTranscript Transcript(ObjectiveAssistanceConversationRow row) =>
        new(db, row);

    private async Task FinishAsync(
        ObjectiveAssistanceConversationRow row,
        string status,
        CancellationToken cancellationToken
    )
    {
        row.Status = status;
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await Transcript(row)
            .AppendAsync("activity", status, null, row.UpdatedAt, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}

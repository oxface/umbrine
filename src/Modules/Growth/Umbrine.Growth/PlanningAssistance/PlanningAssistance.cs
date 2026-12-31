using System.Text.Json;
using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Assistance;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Framework;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Authoring;

namespace Umbrine.Growth.PlanningAssistance;

internal sealed class PlanningAssistance(
    GrowthDbContext db,
    PlanningDraftSources sources,
    PlanningDraftRunner runner,
    MyRoadmap roadmaps,
    Skills skills,
    TargetProfiles profiles,
    IActorContextAccessor actors,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock
) : IGrowthPlanningAssistance
{
    public async Task<GrowthAssistanceStatus> StatusAsync(
        GrowthDraftTarget target,
        CancellationToken cancellationToken
    )
    {
        await AdmitTargetAsync(target, cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    public async Task<GrowthDraftConversation?> LatestAsync(
        GrowthDraftTarget target,
        CancellationToken cancellationToken
    )
    {
        await AdmitTargetAsync(target, cancellationToken);
        var row = await DraftsFor(Owner(), target)
            .AsNoTracking()
            .Where(x => x.Status != "discarded" || x.Proposal != null)
            .OrderBy(x => x.Status == "failed")
            .ThenByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row == null
            ? null
            : await DetailAsync(
                row,
                await CaptureAsync(row, "", cancellationToken),
                cancellationToken
            );
    }

    public async Task<GrowthDraftConversation> GenerateAsync(
        GenerateGrowthDraft request,
        CancellationToken cancellationToken
    )
    {
        var input = await sources.CaptureAsync(
            request.Target,
            request.Instruction,
            request.SelectedRequirements,
            cancellationToken
        );
        PlanningDraftSources.RequireEditable(input);
        if (input.TargetVersion != request.ExpectedTargetVersion)
            throw new GrowthConflictException();
        var hasInstruction = !string.IsNullOrWhiteSpace(request.Instruction);
        if (
            request.Instruction is null
            || request.Target.Kind != GrowthDraftKind.SkillTags && !hasInstruction
        )
            throw new GrowthValidationException("growth.planning.instruction-required");

        if (input.AvailableTags is { Count: 0 })
            throw new GrowthValidationException("growth.skill-tags.no-options");
        GrowthDraftRuntime.ValidateInput(input, PlanningDraftAgent.Message);
        var row = new PlanningDraftConversationRow
        {
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            OrganizationId = db.RequiredOrganization,
            OwnerId = Owner(),
            Kind = request.Target.Kind,
            RoadmapId = request.Target.RoadmapId,
            SkillSlug = request.Target.SkillSlug,
            ProfileSlug = request.Target.ProfileSlug,
            WorkflowVersion = request.Target.Kind switch
            {
                GrowthDraftKind.JobProfile => PlanningDraftWorkflow.JobProfileVersion,
                GrowthDraftKind.SkillTags => PlanningDraftWorkflow.SkillTagsVersion,
                _ => PlanningDraftWorkflow.Version,
            },
            SourceKey = input.SourceKey(),
            SelectedRequirements = JsonSerializer.SerializeToDocument(request.SelectedRequirements),
            UpdatedAt = clock.GetUtcNow(),
        };
        // No business parent lock or FK insertion is held during the provider turn.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.PlanningDraftConversations.Add(row);
            await db.SaveChangesAsync(cancellationToken);
            await new PlanningDraftTranscript(db, row).AppendAsync(
                hasInstruction ? "instruction" : "activity",
                hasInstruction ? request.Instruction : "drafting",
                null,
                clock.GetUtcNow(),
                cancellationToken
            );
            await preparation.CommitAsync(cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        row = await LockAsync(row.Id, row.Version, "preparing", cancellationToken);
        try
        {
            await runner.RunAsync(row, input, null, cancellationToken);
        }
        catch (Exception error)
            when (error
                    is GrowthPlanningAssistanceUnavailableException
                        or InferenceAllowanceException
            )
        {
            // Roll back provisional checkpoints, then record the failed turn so the unfinished
            // preparation never stays the latest conversation.
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();

            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            await LockFailureTargetAsync(row, request.Target, cancellationToken);
            row = await LockAsync(row.Id, row.Version, "preparing", cancellationToken);
            await AdmitTargetAsync(request.Target, cancellationToken);

            await DiscardEarlierFailedAsync(row, request.Target, cancellationToken);
            await FinishAsync(row, "failed", cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }

        // Re-admit after the provider turn so access revoked meanwhile retains no proposal.
        var current = await CaptureAsync(row, "", cancellationToken);
        await RetainProposalAsync(row, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DetailAsync(row, current, cancellationToken);
    }

    public async Task<GrowthDraftConversation> RefineAsync(
        Guid id,
        RefineGrowthDraft request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, request.ExpectedVersion, "review", cancellationToken);
        var input = await CaptureAsync(row, request.Instruction, cancellationToken);
        PlanningDraftSources.RequireEditable(input);
        RequireInstruction(request.Instruction);
        GrowthDraftRuntime.ValidateInput(input, PlanningDraftAgent.Message);
        var transcript = new PlanningDraftTranscript(db, row);
        if (
            (await transcript.ReadAsync(cancellationToken)).Count(x => x.Role == "user")
            >= AgentHistoryPolicy.MaximumConversationTurns
        )
            throw new GrowthValidationException("growth.assistance.turn-limit");
        await transcript.AppendAsync(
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
                resumes ? PlanningDraftDecision.Refine : null,
                cancellationToken
            );
        }
        catch (Exception error)
            when (error
                    is GrowthPlanningAssistanceUnavailableException
                        or InferenceAllowanceException
            )
        {
            // Roll back provisional checkpoints and the instruction, then record the failed turn
            // without advancing the selected proposal.
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            await CaptureAsync(row, "", cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            row = await LockAsync(row.Id, row.Version, "review", cancellationToken);
            row.Version++;
            row.UpdatedAt = clock.GetUtcNow();
            transcript = new PlanningDraftTranscript(db, row);
            await transcript.AppendAsync(
                "instruction",
                request.Instruction,
                null,
                row.UpdatedAt,
                cancellationToken
            );
            await transcript.AppendAsync(
                "activity",
                "failed",
                null,
                row.UpdatedAt,
                cancellationToken
            );
            await db.SaveChangesAsync(cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }

        var current = await CaptureAsync(row, "", cancellationToken);
        row.SourceKey = input.SourceKey();
        await RetainProposalAsync(row, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DetailAsync(row, current, cancellationToken);
    }

    public async Task<GrowthDraftApplication> ApplyAsync(
        Guid id,
        ApplyGrowthDraft request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, request.ExpectedVersion, "review", cancellationToken);
        // All roadmap mutations take this lock first. Inference never holds it.
        if (row.RoadmapId is { } roadmapId)
        {
            await roadmaps.GetRoadmapAsync(roadmapId, cancellationToken);
            await RoadmapWriteLock.AcquireAsync(db, roadmapId, cancellationToken);
        }

        var input = await CaptureAsync(row, "", cancellationToken);
        PlanningDraftSources.RequireEditable(input);
        if (
            input.SourceKey() != row.SourceKey
            || input.TargetVersion != request.ExpectedTargetVersion
            || row.Proposal == null
        )
            throw new GrowthConflictException();
        var proposal = row.Proposal.Deserialize<GrowthPlanningProposal>()!;
        var frameworkDraft = row.Kind is GrowthDraftKind.Skill or GrowthDraftKind.JobProfile;
        if (row.Kind == GrowthDraftKind.JobProfile)
            JobProfileDraftAgent.Validate(proposal.Profile!, proposal.Questions, input);
        else if (row.Kind == GrowthDraftKind.SkillTags)
            SkillTagDraftAgent.ValidateTags(proposal.Tags, input);
        else
            PlanningDraftAgent.Validate(proposal, input);

        var count = row.Kind switch
        {
            GrowthDraftKind.Baseline => proposal.Baselines.Count,
            GrowthDraftKind.SkillTags => proposal.Tags!.Count,
            _ => proposal.Objectives.Count,
        };
        if (
            request.SelectedItems == null
            || request.SelectedItems.Distinct().Count() != request.SelectedItems.Count
            || request.SelectedItems.Any(x => x < 0 || x >= count)
            || !frameworkDraft && request.SelectedItems.Count == 0
            || frameworkDraft && request.SelectedItems.Count != 0
        )
            throw new GrowthValidationException("growth.planning.selection-invalid");
        GrowthDraftApplication result;
        if (row.Kind == GrowthDraftKind.Skill)
            result = new(
                null,
                await skills.SaveDraftCoreAsync(
                    row.SkillSlug!,
                    new(proposal.Skill!, input.TargetVersion),
                    cancellationToken
                ),
                []
            );
        else if (row.Kind == GrowthDraftKind.JobProfile)
            result = new(
                null,
                null,
                [],
                await profiles.SaveDraftCoreAsync(
                    row.ProfileSlug!,
                    new(proposal.Profile!, input.TargetVersion),
                    cancellationToken
                )
            );
        else if (row.Kind == GrowthDraftKind.SkillTags)
        {
            var tagIds = input
                .Skill!.TagIds.Concat(
                    request.SelectedItems.Select(index => proposal.Tags![index].Id)
                )
                .ToArray();
            result = new(
                null,
                await skills.SetTagsCoreAsync(
                    row.SkillSlug!,
                    new(tagIds, input.TargetVersion),
                    cancellationToken
                ),
                []
            );
        }
        else if (row.Kind == GrowthDraftKind.Baseline)
        {
            var selected = request.SelectedItems.Select(x => proposal.Baselines[x]).ToArray();
            var replacements = selected.Select(x => x.Content.SkillSlug).ToHashSet();
            var baselines = input
                .Roadmap!.Content.Baselines.Where(x => !replacements.Contains(x.SkillSlug))
                .Concat(selected.Select(x => x.Content))
                .ToArray();
            result = new(
                await roadmaps.SaveCoreAsync(
                    row.RoadmapId!.Value,
                    new(
                        input.Roadmap.Content with
                        {
                            Baselines = baselines,
                        },
                        input.TargetVersion,
                        input.Roadmap.Title
                    ),
                    cancellationToken
                ),
                null,
                []
            );
        }
        else
            result = new(
                null,
                null,
                await roadmaps.CreatePlannedObjectivesCoreAsync(
                    row.RoadmapId!.Value,
                    input.TargetVersion,
                    request.SelectedItems.Select(x => proposal.Objectives[x]).ToArray(),
                    cancellationToken
                )
            );
        await runner.RunAsync(row, null, PlanningDraftDecision.Adopt, cancellationToken);
        await FinishAsync(row, "applied", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task DiscardAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, expectedVersion, "review", cancellationToken);
        await CaptureAsync(row, "", cancellationToken);
        await runner.RunAsync(row, null, PlanningDraftDecision.Discard, cancellationToken);
        await FinishAsync(row, "discarded", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private IQueryable<PlanningDraftConversationRow> DraftsFor(
        Guid owner,
        GrowthDraftTarget target
    ) =>
        db.PlanningDraftConversations.Where(x =>
            x.OwnerId == owner
            && x.Kind == target.Kind
            && x.RoadmapId == target.RoadmapId
            && x.SkillSlug == target.SkillSlug
            && x.ProfileSlug == target.ProfileSlug
        );

    /// <summary>Serializes failure retention for one author and target in the caller's transaction.</summary>
    /// <remarks>Recheck live source access after this wait and before writing any failure state.</remarks>
    private Task<int> LockFailureTargetAsync(
        PlanningDraftConversationRow row,
        GrowthDraftTarget target,
        CancellationToken cancellationToken
    )
    {
        var key =
            $"growth:planning-draft-failure:{row.OrganizationId:D}:{row.OwnerId:D}:{target.Kind}:{target.RoadmapId:D}:{target.SkillSlug}:{target.ProfileSlug}";
        return db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }

    private Task<int> DiscardEarlierFailedAsync(
        PlanningDraftConversationRow row,
        GrowthDraftTarget target,
        CancellationToken cancellationToken
    ) =>
        DraftsFor(row.OwnerId, target)
            .Where(x => x.Id != row.Id && x.Status == "failed")
            .ExecuteUpdateAsync(
                x => x.SetProperty(draft => draft.Status, "discarded"),
                cancellationToken
            );

    private Task AdmitTargetAsync(GrowthDraftTarget target, CancellationToken cancellationToken) =>
        sources.AdmitAsync(target, cancellationToken);

    private Task<PlanningDraftInput> CaptureAsync(
        PlanningDraftConversationRow row,
        string instruction,
        CancellationToken cancellationToken
    ) =>
        sources.CaptureAsync(
            new(row.Kind, row.RoadmapId, row.SkillSlug, row.ProfileSlug),
            instruction,
            row.SelectedRequirements.Deserialize<ObjectiveRequirement[]>()!,
            cancellationToken
        );

    private async Task RetainProposalAsync(
        PlanningDraftConversationRow row,
        CancellationToken cancellationToken
    )
    {
        row.Status = "review";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await new PlanningDraftTranscript(db, row).AppendAsync(
            "proposal",
            "proposal",
            row.Proposal!.Deserialize<GrowthPlanningProposal>(),
            row.UpdatedAt,
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task FinishAsync(
        PlanningDraftConversationRow row,
        string status,
        CancellationToken cancellationToken
    )
    {
        row.Status = status;
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await new PlanningDraftTranscript(db, row).AppendAsync(
            "activity",
            status,
            null,
            row.UpdatedAt,
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<PlanningDraftConversationRow> LockAsync(
        Guid id,
        long version,
        string status,
        CancellationToken cancellationToken
    )
    {
        var owner = Owner();
        foreach (
            var entry in db
                .ChangeTracker.Entries<PlanningDraftConversationRow>()
                .Where(x => x.Entity.Id == id)
                .ToArray()
        )
            entry.State = EntityState.Detached;
        PlanningDraftConversationRow row;
        try
        {
            row = await db
                .PlanningDraftConversations.FromSqlInterpolated(
                    $"SELECT * FROM growth.planning_draft_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} AND \"OwnerId\" = {owner} FOR UPDATE NOWAIT"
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

        if (row.Version != version || row.Status != status)
            throw new GrowthConflictException();
        return row;
    }

    private async Task<GrowthDraftConversation> DetailAsync(
        PlanningDraftConversationRow row,
        PlanningDraftInput input,
        CancellationToken cancellationToken
    ) =>
        new(
            row.Id,
            row.Version,
            new(row.Kind, row.RoadmapId, row.SkillSlug, row.ProfileSlug),
            row.SelectedRequirements.Deserialize<ObjectiveRequirement[]>()!,
            row.Status,
            row.Status == "review" && row.SourceKey != input.SourceKey(),
            row.Proposal?.Deserialize<GrowthPlanningProposal>(),
            await new PlanningDraftTranscript(db, row).ReadAsync(cancellationToken)
        );

    private Guid Owner()
    {
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var user))
            throw new AccessDeniedException();
        return user;
    }

    private static void RequireInstruction(string? instruction)
    {
        if (string.IsNullOrWhiteSpace(instruction))
            throw new GrowthValidationException("growth.planning.instruction-required");
    }
}

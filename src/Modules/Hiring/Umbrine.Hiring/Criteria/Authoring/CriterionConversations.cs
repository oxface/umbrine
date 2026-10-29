using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Criteria.Authoring;

internal sealed class CriterionConversations(
    HiringDbContext db,
    CriteriaService library,
    HiringAccess access,
    ICriterionChatClientFactory clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    CriterionWorkflowRunner workflow
) : ICriterionConversations
{
    public async Task<CriterionAssistanceStatus> StatusAsync(CancellationToken token)
    {
        await access.RequireAsync(true, token);
        return new(
            clients.IsAvailable && await allowance.IsConfiguredAsync(db.RequiredOrganization, token)
        );
    }

    public async Task<CriterionConversation?> GetAsync(
        string criterionSlug,
        CancellationToken token
    )
    {
        await access.RequireAsync(true, token);
        var criterion = await library.Find(criterionSlug, token);
        var owner = access.UserId;
        var row = await db
            .Conversations.AsNoTracking()
            .Where(x => x.CriterionId == criterion.Id && x.OwnerId == owner)
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(token);
        return row is null ? null : await PresentAsync(row, criterion.Version, token);
    }

    public async Task<CriterionConversation> GenerateAsync(
        string criterionSlug,
        GenerateCriterionProposal request,
        CancellationToken token
    )
    {
        await access.RequireAsync(true, token);
        ValidateInstruction(request.Instruction, request.Scope);
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var criterion = await library.Find(criterionSlug, token);
        criterion.Check(request.ExpectedVersion);
        var revision = await library.Draft(criterion, token);
        var input = Input(revision, request.Instruction, request.Scope);
        // Validate size/scale before reserving quota or recording a conversation.
        ValidateInput(input);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var row = new CriterionConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            CriterionId = criterion.Id,
            OwnerId = access.UserId,
            InputVersion = criterion.Version,
            Scope = request.Scope,
            WorkflowVersion = CriterionAuthoringWorkflow.DefinitionVersion,
            Model = CriterionDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        db.Conversations.Add(row);
        await db.SaveChangesAsync(token);
        await AppendAsync(row, "instruction", request.Instruction, token);
        await AppendAsync(row, "activity", "preparing", token);
        await AppendAsync(row, "activity", "drafting", token);
        await RunProposalAsync(
            row,
            request.Instruction,
            true,
            () => workflow.StartAsync(row, input, revision.Content, token),
            token
        );
        await ProposalAsync(row, token);
        await access.RequireAsync(true, token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return await PresentAsync(row, await CurrentVersion(criterion.Id, token), token);
    }

    public async Task<CriterionConversation> RefineAsync(
        string criterionSlug,
        Guid conversationId,
        RefineCriterionProposal request,
        CancellationToken token
    )
    {
        await access.RequireAsync(true, token);
        ValidateInstruction(request.Instruction, request.Scope);
        var criterion = await library.Find(criterionSlug, token);
        criterion.Check(request.ExpectedVersion);
        var revision = await library.Draft(criterion, token);
        var input = Input(revision, request.Instruction, request.Scope);
        ValidateInput(input);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var row = await Locked(criterion.Id, conversationId, request.ConversationVersion, token);
        if ((await Transcript(row).ReadAsync(token)).Count(x => x.Role == "user") >= 20)
            throw new HiringValidationException("hiring.assistance.conversation-full");
        row.InputVersion = criterion.Version;
        row.Scope = request.Scope;
        await AppendAsync(row, "instruction", request.Instruction, token);
        await AppendAsync(row, "activity", "preparing", token);
        await AppendAsync(row, "activity", "drafting", token);
        await RunProposalAsync(
            row,
            request.Instruction,
            false,
            () =>
                workflow.RunDecisionAsync(
                    row,
                    new(
                        CriterionReviewDecision.Refine,
                        input.Feedback,
                        revision.Content,
                        revision.Context,
                        request.Scope
                    ),
                    revision.Content,
                    token
                ),
            token
        );
        await ProposalAsync(row, token);
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await access.RequireAsync(true, token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return await PresentAsync(row, await CurrentVersion(criterion.Id, token), token);
    }

    public async Task<CriterionDetail> AdoptAsync(
        string criterionSlug,
        Guid conversationId,
        AdoptCriterionProposal request,
        CancellationToken token
    )
    {
        await access.RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var criterion = await library.Find(criterionSlug, token);
        criterion.Check(request.ExpectedVersion);
        var row = await Locked(criterion.Id, conversationId, request.ConversationVersion, token);
        if (row.InputVersion != criterion.Version || row.ProposalJson is null)
            throw new HiringConflictException();
        var revision = await library.Draft(criterion, token);
        await workflow.RunDecisionAsync(
            row,
            new(CriterionReviewDecision.Accept),
            revision.Content,
            token
        );
        var proposal = JsonSerializer.Deserialize<CriterionDraft>(row.ProposalJson)!;
        // Draft write, accepted provenance and conversation completion commit atomically.
        var result = await library.AdoptAsync(criterion, proposal, row.Id, token);
        await AppendAsync(row, "activity", "applied", token);
        row.Status = "applied";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return result;
    }

    public async Task<CriterionConversation> DiscardAsync(
        string criterionSlug,
        Guid conversationId,
        CloseCriterionConversation request,
        CancellationToken token
    )
    {
        await access.RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var criterion = await library.Find(criterionSlug, token);
        var row = await Locked(criterion.Id, conversationId, request.ConversationVersion, token);
        await workflow.RunDecisionAsync(row, new(CriterionReviewDecision.Discard), null, token);
        await AppendAsync(row, "activity", "discarded", token);
        row.Status = "discarded";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return await PresentAsync(row, criterion.Version, token);
    }

    private async Task<CriterionConversationRow> Locked(
        Guid criterion,
        Guid id,
        long version,
        CancellationToken token
    )
    {
        var owner = access.UserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        CriterionConversationRow row;
        try
        {
            row =
                await db
                    .Conversations.FromSqlInterpolated(
                        $"SELECT * FROM hiring.criterion_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} AND \"CriterionId\" = {criterion} AND \"OwnerId\" = {owner} FOR UPDATE NOWAIT"
                    )
                    .SingleOrDefaultAsync(token)
                ?? throw new CriterionNotFoundException();
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable }
            )
        {
            throw new HiringConflictException();
        }

        if (row.Version != version || row.Status != "review")
            throw new HiringConflictException();
        return row;
    }

    private static void ValidateInput(CriterionDraftInput input)
    {
        CriterionContentPolicy.ValidateScale(
            input.RatingScale ?? CriterionRatingScales.Proficiency
        );
        try
        {
            CriterionDraftAgent.CreateMessage(input);
        }
        catch (ArgumentException)
        {
            throw new HiringValidationException("hiring.assistance.input-too-long");
        }
    }

    private static void ValidateInstruction(string instruction, CriterionProposalScope scope)
    {
        if (
            string.IsNullOrWhiteSpace(instruction)
            || instruction.Length > 4000
            || !Enum.IsDefined(scope)
        )
            throw new HiringValidationException("hiring.assistance.instruction-invalid");
    }

    private static CriterionDraftInput Input(
        CriterionRevisionRow revision,
        string instruction,
        CriterionProposalScope scope
    ) =>
        new(
            revision.Context,
            revision.Content,
            instruction,
            revision.Content.Levels.Select(x => new RatingScaleLevel(x.Key, x.Label)).ToArray(),
            scope
        );

    private CriterionTranscript Transcript(CriterionConversationRow row) =>
        new(db, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendAsync(
        CriterionConversationRow row,
        string type,
        string text,
        CancellationToken token
    ) => Transcript(row).AppendAsync(type, text, null, clock.GetUtcNow(), token);

    private async Task ProposalAsync(CriterionConversationRow row, CancellationToken token)
    {
        var proposal = JsonSerializer.Deserialize<CriterionDraft>(row.ProposalJson!)!;
        await Transcript(row)
            .AppendAsync("proposal", "proposal", proposal, clock.GetUtcNow(), token);
        await AppendAsync(row, "activity", "review", token);
    }

    private async Task RunProposalAsync(
        CriterionConversationRow row,
        string instruction,
        bool initial,
        Func<Task> run,
        CancellationToken token
    )
    {
        try
        {
            await run();
        }
        catch (Exception error)
            when (error is AuthoringUnavailableException or InferenceAllowanceException)
        {
            // Failed inference cannot commit a new context/checkpoint/proposal. Keep its visible
            // failure separately, after rollback, without advancing the previously selected head.
            var transaction = db.Database.CurrentTransaction!;
            await transaction.RollbackAsync(token);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            await access.RequireAsync(true, token);
            await using var failure = await db.Database.BeginTransactionAsync(token);
            CriterionConversationRow retained;
            if (initial)
            {
                retained = new CriterionConversationRow
                {
                    OrganizationId = row.OrganizationId,
                    Id = row.Id,
                    CriterionId = row.CriterionId,
                    OwnerId = row.OwnerId,
                    InputVersion = row.InputVersion,
                    Scope = row.Scope,
                    WorkflowVersion = row.WorkflowVersion,
                    Model = row.Model,
                    Deployment = row.Deployment,
                    Status = "failed",
                    UpdatedAt = clock.GetUtcNow(),
                };
                db.Conversations.Add(retained);
            }
            else
            {
                retained = await Locked(row.CriterionId, row.Id, row.Version, token);
                retained.Version++;
                retained.UpdatedAt = clock.GetUtcNow();
            }

            await AppendAsync(retained, "instruction", instruction, token);
            await AppendAsync(retained, "activity", "failed", token);
            await db.SaveChangesAsync(token);
            await failure.CommitAsync(token);
            throw;
        }
    }

    private Task<long> CurrentVersion(Guid id, CancellationToken token) =>
        db.Criteria.AsNoTracking().Where(x => x.Id == id).Select(x => x.Version).SingleAsync(token);

    private async Task<CriterionConversation> PresentAsync(
        CriterionConversationRow row,
        long version,
        CancellationToken token
    )
    {
        var messages = await Transcript(row).ReadAsync(token);
        return new(
            row.Id,
            row.Version,
            row.InputVersion,
            row.Status,
            messages,
            row.ProposalJson is null
                ? null
                : JsonSerializer.Deserialize<CriterionDraft>(row.ProposalJson),
            row.Scope,
            version != row.InputVersion
        );
    }
}

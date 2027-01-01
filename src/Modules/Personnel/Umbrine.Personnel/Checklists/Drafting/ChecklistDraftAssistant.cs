using System.Text.Json;
using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Authoring;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Checklists.Drafting;

internal sealed partial class ChecklistDraftAssistant(
    PersonnelDbContext db,
    [FromKeyedServices(ChecklistPurpose.Onboarding)] ChecklistCases onboarding,
    [FromKeyedServices(ChecklistPurpose.Offboarding)] ChecklistCases offboarding,
    IActorContextAccessor actors,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    ILogger<ChecklistDraftAssistant> logger
) : IChecklistDraftAssistant
{
    public async Task<ChecklistDraftAssistantWorkspace> GetAsync(
        string personSlug,
        ChecklistPurpose purpose,
        Guid? periodId,
        CancellationToken cancellationToken
    )
    {
        var item = await RequireDraftAsync(personSlug, purpose, periodId, cancellationToken);
        return await WorkspaceAsync(
            await FindAsync(item.Id, OwnerId, cancellationToken),
            cancellationToken
        );
    }

    public async Task<ChecklistDraftAssistantWorkspace> SendAsync(
        string personSlug,
        ChecklistPurpose purpose,
        Guid? periodId,
        DraftChecklistActivities request,
        CancellationToken cancellationToken
    )
    {
        var item = await RequireDraftAsync(personSlug, purpose, periodId, cancellationToken);
        var ownerId = OwnerId;
        if (request.Instruction?.Trim() is not { Length: > 0 and <= 4000 } instruction)
            throw new PersonnelValidationException(
                "personnel.checklist-assistant.instruction-invalid"
            );

        var conversation = await FindAsync(item.Id, ownerId, cancellationToken);
        if (
            item.Version != request.ExpectedCaseVersion
            || (conversation?.Version ?? 0) != request.ExpectedConversationVersion
        )
            throw new PersonnelConflictException();

        var fresh = request.StartFresh || conversation is null;
        if (!fresh && conversation?.State.CaseVersion != item.Version)
            throw new PersonnelConflictException();
        if (
            !fresh
            && conversation?.State.Turns.Count >= AgentHistoryPolicy.MaximumConversationTurns
        )
            throw new PersonnelValidationException("personnel.checklist-assistant.turn-limit");

        var maximum = Math.Min(10, 30 - item.Activities.Count);
        if (maximum <= 0)
            throw new PersonnelValidationException("personnel.checklist.activities-invalid");
        if (!clients.IsAvailable)
            throw new ChecklistDraftUnavailableException();

        string[] titles;
        JsonElement session;
        try
        {
            using var client = clients.CreateMetered(
                ChecklistDraftAgent.Model,
                allowance,
                db.RequiredOrganization
            );
            var result = await ChecklistDraftAgent.RunAsync(
                client,
                new(
                    item.Purpose,
                    item.Activities.OrderBy(activity => activity.Position)
                        .Select(activity => activity.Title)
                        .ToArray(),
                    instruction,
                    maximum
                ),
                fresh ? null : conversation?.State.Session,
                cancellationToken
            );
            titles = result.Proposal.Titles.Select(title => title.Trim()).ToArray();
            session = result.Session;
        }
        catch (InferenceAllowanceException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            LogFailure(logger, error.GetType().Name);
            throw new ChecklistDraftUnavailableException();
        }

        var current = await RequireDraftAsync(personSlug, purpose, periodId, cancellationToken);
        if (current.Id != item.Id || current.Version != item.Version)
            throw new PersonnelConflictException();
        if (conversation is null)
        {
            conversation = new()
            {
                CaseId = item.Id,
                OrganizationId = db.RequiredOrganization,
                OwnerId = ownerId,
            };
            db.Set<ChecklistDraftConversationRow>().Add(conversation);
        }

        conversation.Record(item.Version, new(instruction, titles), session, fresh);

        // Begun only after the model call, which must not hold a transaction open.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PersonnelConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_checklist_draft_conversations",
                    }
            )
        {
            throw new PersonnelConflictException();
        }

        await transaction.CommitAsync(cancellationToken);

        return await WorkspaceAsync(conversation, cancellationToken);
    }

    // Human owners only; the permission admission already refuses other principals, this keeps the
    // private conversation owner from ever being a non-person or an unparseable identifier.
    private Guid OwnerId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParseExact(actor.Id.Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();

    private Task<ChecklistCaseRecord> RequireDraftAsync(
        string slug,
        ChecklistPurpose purpose,
        Guid? periodId,
        CancellationToken token
    ) =>
        (
            purpose switch
            {
                ChecklistPurpose.Onboarding => onboarding,
                ChecklistPurpose.Offboarding => offboarding,
                _ => throw new ArgumentOutOfRangeException(nameof(purpose)),
            }
        ).GetDraftForAssistanceAsync(slug, periodId, token);

    private Task<ChecklistDraftConversationRow?> FindAsync(
        Guid caseId,
        Guid ownerId,
        CancellationToken token
    ) =>
        db.Set<ChecklistDraftConversationRow>()
            .SingleOrDefaultAsync(row => row.CaseId == caseId && row.OwnerId == ownerId, token);

    private async Task<ChecklistDraftAssistantWorkspace> WorkspaceAsync(
        ChecklistDraftConversationRow? conversation,
        CancellationToken cancellationToken
    ) =>
        new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken),
            conversation?.Describe()
        );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Checklist generation failed with {ErrorType}."
    )]
    private static partial void LogFailure(ILogger logger, string errorType);
}

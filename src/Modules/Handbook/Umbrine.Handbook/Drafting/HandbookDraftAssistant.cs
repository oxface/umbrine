using System.Text.Json;
using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Contracts;
using Umbrine.Handbook.Pages;
using Umbrine.Handbook.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Authoring;

namespace Umbrine.Handbook.Drafting;

internal sealed partial class HandbookDraftAssistant(
    HandbookDbContext db,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    ILogger<HandbookDraftAssistant> logger
) : IHandbookDraftAssistant
{
    public async Task<HandbookDraftAssistantWorkspace> GetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var page = await RequireEditablePageAsync(slug, cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken),
            (await FindAsync(page.Id, OwnerId, cancellationToken))?.Describe()
        );
    }

    public async Task<HandbookDraftAssistantWorkspace> SendAsync(
        string slug,
        DraftHandbookMarkdown request,
        CancellationToken cancellationToken
    )
    {
        var page = await RequireEditablePageAsync(slug, cancellationToken);
        var ownerId = OwnerId;
        if (
            request.Instruction?.Trim() is not { Length: > 0 and <= 12_000 } instruction
            || instruction.Contains('\0', StringComparison.Ordinal)
        )
            throw new HandbookValidationException("handbook.assistant.notes-invalid");

        if (
            request.EditorMarkdown
                is not { Length: <= HandbookPageContent.MarkdownLimit } editorMarkdown
            || editorMarkdown.Contains('\0', StringComparison.Ordinal)
        )
            throw new HandbookValidationException("handbook.page.markdown-invalid");

        var conversation = await FindAsync(page.Id, ownerId, cancellationToken);
        if (
            page.Version != request.ExpectedPageVersion
            || (conversation?.Version ?? 0) != request.ExpectedConversationVersion
        )
            throw new HandbookConflictException();

        if (conversation?.State.Instructions.Count >= AgentHistoryPolicy.MaximumConversationTurns)
            throw new HandbookValidationException("handbook.assistant.turn-limit");

        if (!clients.IsAvailable)
            throw new HandbookDraftUnavailableException();

        var hasMatchingProposal =
            conversation?.State.PageVersion == page.Version
            && conversation.State.EditorMarkdown == editorMarkdown;
        string markdown;
        JsonElement session;
        try
        {
            using var client = clients.CreateMetered(
                HandbookDraftAgent.Model,
                allowance,
                db.RequiredOrganization
            );
            (markdown, session) = await HandbookDraftAgent.RunAsync(
                client,
                new(page.Draft.Title, editorMarkdown, instruction, hasMatchingProposal),
                conversation?.State.Session,
                cancellationToken
            );
        }
        catch (InferenceAllowanceException)
        {
            throw;
        }
        catch (HandbookValidationException)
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
            throw new HandbookDraftUnavailableException();
        }

        var current = await RequireEditablePageAsync(slug, cancellationToken);
        if (current.Id != page.Id || current.Version != page.Version)
            throw new HandbookConflictException();

        if (conversation is null)
        {
            conversation = new()
            {
                OrganizationId = db.RequiredOrganization,
                PageId = page.Id,
                OwnerId = ownerId,
            };
            db.Set<HandbookDraftConversationRow>().Add(conversation);
        }

        conversation.Record(page.Version, editorMarkdown, instruction, markdown, session);

        // Begun only after the model call, which must not hold a transaction open.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HandbookConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: HandbookDraftConversationConfiguration.PrimaryKey,
                    }
            )
        {
            throw new HandbookConflictException();
        }

        await transaction.CommitAsync(cancellationToken);

        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken),
            conversation.Describe()
        );
    }

    // Human owners only; the permission admission already refuses other principals, this keeps the
    // private conversation owner from ever being a non-person or an unparseable identifier.
    private Guid OwnerId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParseExact(actor.Id.Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();

    private async Task<HandbookPage> RequireEditablePageAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        if (!await permissions.IsAllowedAsync(HandbookPermissions.ManageDrafts, cancellationToken))
            throw new AccessDeniedException();

        return await db
            .Pages.AsNoTracking()
            .SingleOrDefaultAsync(page => page.Slug == slug, cancellationToken)
            ?? throw new HandbookPageNotFoundException();
    }

    private Task<HandbookDraftConversationRow?> FindAsync(
        Guid pageId,
        Guid ownerId,
        CancellationToken cancellationToken
    ) =>
        db.Set<HandbookDraftConversationRow>()
            .SingleOrDefaultAsync(
                row => row.PageId == pageId && row.OwnerId == ownerId,
                cancellationToken
            );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Handbook generation failed with {ErrorType}."
    )]
    private static partial void LogFailure(ILogger logger, string errorType);
}

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Npgsql;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Authoring;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting.Drafting;

internal sealed partial class TimeEntryDrafting(
    TimeReportingDbContext db,
    TimeReportingOperations reporting,
    IProjectTimeReportingDirectory projects,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    ILogger<TimeEntryDrafting> logger
) : ITimeEntryDrafting
{
    public async Task<TimeEntryDraftWorkspace> GetAsync(
        DateOnly month,
        CancellationToken cancellationToken
    )
    {
        var period = TimeReportingOperations.ReadMonth(month);
        var person = await reporting.GetLinkedPersonAsync(cancellationToken);
        var thread = await FindThreadAsync(person.Id, period, cancellationToken);
        if (thread is null)
            return new(
                clients.IsAvailable
                    && await allowance.IsConfiguredAsync(db.OrganizationId, cancellationToken),
                null
            );

        var context = await ReadContextAsync(person.Id, period, cancellationToken);
        var today = await reporting.GetTodayAsync(cancellationToken);

        return await WorkspaceAsync(thread, context, today, cancellationToken);
    }

    public async Task<TimeEntryDraftWorkspace> SendAsync(
        DateOnly month,
        DraftTimeEntries request,
        CancellationToken cancellationToken
    )
    {
        if (request.Instruction?.Trim() is not { Length: > 0 and <= 12000 } instruction)
            throw new TimeReportingValidationException(
                "time-reporting.assistant.instruction-invalid"
            );

        var period = TimeReportingOperations.ReadMonth(month);
        var person = await reporting.GetLinkedPersonAsync(cancellationToken);
        await reporting.RequireOpenMonthAsync(person.Id, month, cancellationToken);

        var thread = await FindThreadAsync(person.Id, period, cancellationToken);
        if ((thread?.Version ?? 0) != (request.ExpectedVersion ?? 0))
            throw new TimeEntryDraftConflictException();

        var context = await ReadContextAsync(person.Id, period, cancellationToken);
        var today = await reporting.GetTodayAsync(cancellationToken);
        var fresh = request.StartFresh || thread?.State.Session is null;
        if (!fresh && thread is not null && thread.IsStale(context))
            throw new TimeEntryDraftConflictException();

        if (!fresh && thread?.State.Turns.Count >= AgentHistoryPolicy.MaximumConversationTurns)
            throw new TimeReportingValidationException("time-reporting.assistant.turn-limit");

        if (!clients.IsAvailable)
            throw new TimeEntryDraftUnavailableException();

        ChatMessage message;
        try
        {
            message = TimeEntryDraftAgent.Message(instruction, month, today, context.Projects);
        }
        catch (ArgumentException)
        {
            throw new TimeReportingValidationException("inference.input-too-large");
        }

        TimeEntryDraftProposal proposal;
        JsonElement session;
        try
        {
            using var client = clients.CreateMetered(
                TimeEntryDraftAgent.Model,
                allowance,
                db.OrganizationId
            );
            (proposal, session) = await TimeEntryDraftAgent.RunAsync(
                client,
                message,
                fresh ? null : thread?.State.Session,
                cancellationToken
            );
            context.Preview(proposal, today);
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
            LogDraftFailure(logger, error.GetType().Name);
            throw new TimeEntryDraftUnavailableException();
        }

        // A long model call cannot keep an open-month lock or preserve a revoked assignment.
        if ((await reporting.GetLinkedPersonAsync(cancellationToken)).Id != person.Id)
            throw new TimeEntryDraftConflictException();

        await reporting.RequireOpenMonthAsync(person.Id, month, cancellationToken);
        var currentContext = await ReadContextAsync(person.Id, period, cancellationToken);
        if (currentContext.Fingerprint != context.Fingerprint)
            throw new TimeEntryDraftConflictException();

        if (thread is null)
        {
            thread = new(db.OrganizationId, reporting.UserId, person.Id, month);
            db.DraftAssistants.Add(thread);
        }

        thread.Record(
            context.Fingerprint,
            instruction,
            proposal,
            session,
            clock.GetUtcNow(),
            fresh
        );

        // Begun only after the model call, which must not hold a transaction open.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await WorkspaceAsync(thread, context, today, cancellationToken);
    }

    public async Task<TimeEntryDraftWorkspace> ApplyAsync(
        DateOnly month,
        ApplyTimeEntryDraft request,
        CancellationToken cancellationToken
    )
    {
        var period = TimeReportingOperations.ReadMonth(month);
        var person = await reporting.GetLinkedPersonAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await reporting.LockOpenMonthAsync(person.Id, month, cancellationToken);

        var thread = await FindThreadAsync(person.Id, period, cancellationToken)
            ?? throw new TimeEntryDraftConflictException();
        var proposal = thread.RequireProposal(request.ExpectedVersion);
        var context = await ReadContextAsync(person.Id, period, cancellationToken);
        if (thread.IsStale(context))
            throw new TimeEntryDraftConflictException();

        if (
            request.SelectedRows is not { Count: > 0 } rows
            || rows.Count != rows.Distinct().Count()
            || rows.Any(index => index < 0 || index >= proposal.Entries.Count)
        )
            throw new TimeReportingValidationException(
                "time-reporting.assistant.selection-invalid"
            );

        var today = await reporting.GetTodayAsync(cancellationToken);
        var drafts = rows.Select(index => proposal.Entries[index])
            .Select(entry => new CreateTimeEntry(
                entry.WorkDate,
                entry.ProjectId,
                entry.ArticleId,
                entry.Hours,
                entry.WorkDate > today
            ))
            .ToArray();
        await reporting.RecordDraftsAsync(person, period, drafts, cancellationToken);
        thread.Complete();
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await WorkspaceAsync(thread, context, today, cancellationToken);
    }

    public async Task<TimeEntryDraftWorkspace> DiscardAsync(
        DateOnly month,
        DiscardTimeEntryDraft request,
        CancellationToken cancellationToken
    )
    {
        var period = TimeReportingOperations.ReadMonth(month);
        var person = await reporting.GetLinkedPersonAsync(cancellationToken);
        var thread = await FindThreadAsync(person.Id, period, cancellationToken)
            ?? throw new TimeEntryDraftConflictException();
        thread.RequireProposal(request.ExpectedVersion);
        var context = await ReadContextAsync(person.Id, period, cancellationToken);
        var today = await reporting.GetTodayAsync(cancellationToken);
        thread.Complete();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await WorkspaceAsync(thread, context, today, cancellationToken);
    }

    private Task<TimeEntryDraftThread?> FindThreadAsync(
        Guid personId,
        ReportingMonth month,
        CancellationToken cancellationToken
    ) =>
        db.DraftAssistants.SingleOrDefaultAsync(
            row =>
                row.OwnerId == reporting.UserId
                && row.PersonId == personId
                && row.MonthStart == month.FirstDate,
            cancellationToken
        );

    private async Task<TimeEntryDraftContext> ReadContextAsync(
        Guid personId,
        ReportingMonth month,
        CancellationToken cancellationToken
    )
    {
        var start = month.FirstDate;
        var end = new DateOnly(
            start.Year,
            start.Month,
            DateTime.DaysInMonth(start.Year, start.Month)
        );

        return new(
            await projects.ListAssignedReportingProjectsAsync(
                personId,
                start,
                end,
                cancellationToken
            )
        );
    }

    private async Task<TimeEntryDraftWorkspace> WorkspaceAsync(
        TimeEntryDraftThread thread,
        TimeEntryDraftContext context,
        DateOnly today,
        CancellationToken cancellationToken
    ) =>
        new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.OrganizationId, cancellationToken),
            thread.ToConversation(context, today)
        );

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new TimeEntryDraftConflictException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_draft_assistants",
                    }
            )
        {
            throw new TimeEntryDraftConflictException();
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Time-entry drafting failed with {ErrorType}"
    )]
    private static partial void LogDraftFailure(ILogger logger, string errorType);
}

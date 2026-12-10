using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Checklists;

internal sealed partial class ChecklistCases
{
    public async Task<ChecklistWorkspace> ChangeAnchorAsync(
        string personSlug,
        ChangeChecklistAnchor request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    )
    {
        var personId = await RequireCoordinatorAsync(personSlug, cancellationToken);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );
            await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);
            var current = await FindEmploymentAsync(personId, periodId, cancellationToken)
                ?? throw new ChecklistNotFoundException();
            var item = await CaseAsync(current.Id, cancellationToken)
                ?? throw new ChecklistNotFoundException();
            item.RequireActive(request.ExpectedVersion);
            if (request.Date == default)
                throw new PersonnelValidationException("personnel.checklist.deadline-invalid");
            if (request.Date == item.AnchorOn)
                return await WorkspaceAsync(current, item, cancellationToken);

            var employment = await db.Set<EmploymentPeriodRow>()
                .SingleAsync(period => period.Id == current.Id, cancellationToken);
            var otherPeriods = db.Set<EmploymentPeriodRow>()
                .Where(period => period.PersonId == personId && period.Id != employment.Id);
            if (
                await otherPeriods.AnyAsync(
                    period =>
                        period.StartOn >= employment.StartOn
                        || (
                            purpose == ChecklistPurpose.Onboarding
                            && (period.EndOn == null || period.EndOn >= request.Date)
                        ),
                    cancellationToken
                )
            )
                throw new PersonnelValidationException("personnel.employment.date-overlap");

            DateTimeOffset? cutoff = null;
            if (purpose == ChecklistPurpose.Onboarding)
            {
                employment.RescheduleJoining(request.Date);
            }
            else
            {
                employment.RescheduleEnd(request.Date);
                var access = await ReadMembershipAccessAsync(personId, cancellationToken);
                cutoff = access is { IsActive: true } ? access.SuspensionAt : null;
            }

            var calendar = await ReadDueDatesAsync(personId, cancellationToken);
            var previous = item.AnchorOn;
            item.ChangeAnchor(request, cutoff);
            if (purpose == ChecklistPurpose.Onboarding)
                await managerResults.ObserveAsync(item, cancellationToken);

            var changes = item.ProposeDeadlines(calendar);
            StageDates(
                item,
                "date-changed",
                new(
                    PreviousDate: previous,
                    NewDate: request.Date,
                    DeadlineChanges: changes,
                    SuspensionAt: cutoff
                )
            );
            audit.Stage(
                "person",
                personId,
                "employment.date-changed",
                new EmploymentDateChangedV1(
                    employment.Id,
                    purpose == ChecklistPurpose.Onboarding,
                    previous,
                    request.Date
                )
            );
            await SaveAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return await WorkspaceAsync(employment, item, cancellationToken);
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
            )
        {
            throw new PersonnelConflictException();
        }
    }

    private async Task<ChecklistDueDates> ReadDueDatesAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var calendar = await organizations.GetWorkingCalendarConfigurationAsync(cancellationToken);
        var location = calendar.LocationHolidays is { Count: > 0 }
            ? (await locations.ReadAsync([personId], cancellationToken)).GetValueOrDefault(personId)
            : null;
        return new(calendar, location);
    }

    public Task<ChecklistWorkspace> ApplyProposedDeadlinesAsync(
        string personSlug,
        ChangeChecklistState request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    ) =>
        ChangeAsync(
            personSlug,
            (item, _) =>
            {
                var changes = item.ApplyProposedDeadlines(request.ExpectedVersion);
                StageDates(item, "deadlines-applied", new(DeadlineChanges: changes));
                return Task.CompletedTask;
            },
            periodId,
            cancellationToken
        );

    public Task<ChecklistWorkspace> AdjustDeadlineAsync(
        string personSlug,
        AdjustChecklistDeadline request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    ) =>
        ChangeAsync(
            personSlug,
            (item, _) =>
            {
                var change = item.AdjustDeadline(request);
                StageDates(item, "deadline-adjusted", new(DeadlineChanges: [change]));
                return Task.CompletedTask;
            },
            periodId,
            cancellationToken
        );

    private void StageDates(
        ChecklistCaseRecord item,
        string action,
        ChecklistAudit.Details details
    ) =>
        audit.Stage(
            ChecklistAudit.CaseSubject(purpose),
            item.Id,
            $"{purpose.AuditPrefix()}.{action}",
            details
        );
}

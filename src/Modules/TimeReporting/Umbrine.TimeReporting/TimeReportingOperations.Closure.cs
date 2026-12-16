using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<ReportingMonthClosing> CloseAsync(
        Guid personId,
        DateOnly month,
        CloseReportingMonth request,
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(
                TimeReportingPermissions.CloseMonths,
                cancellationToken
            )
        )
            throw new AccessDeniedException();

        var period = ReadMonth(month);
        var person = (await personnel.ListAsync(cancellationToken)).SingleOrDefault(person =>
            person.Id == personId
        ) ?? throw new ReportingPersonNotFoundException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockPersonReportingAsync(personId, cancellationToken);
        var existing = await FindMonthClosureAsync(personId, month, cancellationToken);
        if (existing is not null)
            return existing.ToClosing();

        var checkpoint = await ReadCoveragePeriodAsync(
            ReportingCoveragePeriod.Month,
            month,
            cancellationToken
        );
        var rows = await ReadMonthEntriesAsync([personId], month, cancellationToken);
        var pendingOvertime = await ReadPeopleWithPendingOvertimeAsync(
            [personId],
            checkpoint.Range,
            cancellationToken
        );
        var workingHours = await ReadWorkingHoursAsync(
            checkpoint.Calendar,
            checkpoint.Range,
            checkpoint.Settings.Policy,
            [personId],
            cancellationToken
        );
        var absences = await absenceReporting.ProjectAsync(
            [person],
            checkpoint.Range,
            checkpoint.Today,
            checkpoint.Now,
            checkpoint.Calendar,
            checkpoint.Settings,
            workingHours,
            cancellationToken
        );
        var capacity = workingHours[personId];
        var coverage = ReportingCoverageCalculator.Measure(
            checkpoint.Range,
            capacity,
            0,
            0,
            absences.Entries,
            absences.PeopleWithUnmappedAbsence.Contains(personId)
        );
        var report = RestorePeriod(personId, period, rows);
        var pendingCorrections = await ReadPeopleWithPendingAbsenceAdjustmentsAsync(
            [personId],
            month,
            cancellationToken
        );
        var facts = ClosureFacts(
            coverage,
            pendingOvertime.Contains(personId),
            pendingCorrections.Contains(personId)
        );
        var basis = ClosedAbsenceBasis.Capture(
            month,
            capacity,
            await absenceReporting.ReadDestinationsAsync(
                checkpoint.Settings.Policy,
                cancellationToken
            )
        );
        var actor = CurrentActor();
        // A coordinator never counts pending leave for a person any of their accounts is or was linked to.
        var countPendingLeave =
            request.CountPendingLeave
            && !(
                await personnel.ListSubjectPersonIdsAsync(actor.UserId, cancellationToken)
            ).Contains(person.Id);
        ReportingMonthClosure closing;
        try
        {
            closing = ReportingMonthClosure.Capture(
                report,
                facts,
                absences.Entries,
                countPendingLeave,
                actor,
                basis
            );
        }
        catch (InvalidOperationException)
        {
            throw new ReportingMonthNotReadyException();
        }

        db.MonthClosures.Add(closing);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return closing.ToClosing();
    }

    private Task<int> LockPersonReportingAsync(
        Guid personId,
        CancellationToken cancellationToken
    ) => ReportingPersonLock.AcquireAsync(db, personId, cancellationToken);

    /// <summary>Serializes writes in the caller's open reporting month, inside the caller's transaction.</summary>
    internal async Task LockOpenMonthAsync(
        Guid personId,
        DateOnly month,
        CancellationToken cancellationToken
    )
    {
        await LockPersonReportingAsync(personId, cancellationToken);
        await RequireOpenMonthAsync(personId, month, cancellationToken);
    }

    /// <summary>Refuses work on an already closed reporting month.</summary>
    internal async Task RequireOpenMonthAsync(
        Guid personId,
        DateOnly month,
        CancellationToken cancellationToken
    )
    {
        if (
            await db.MonthClosures.AnyAsync(
                row => row.PersonId == personId && row.MonthStart == month,
                cancellationToken
            )
        )
            throw new ReportingMonthClosedException();
    }

    private Task<ReportingMonthClosure?> FindMonthClosureAsync(
        Guid personId,
        DateOnly month,
        CancellationToken cancellationToken
    ) =>
        db
            .MonthClosures.AsNoTracking()
            .SingleOrDefaultAsync(
                row => row.PersonId == personId && row.MonthStart == month,
                cancellationToken
            );

    private Task<TimeEntryRecord[]> ReadMonthEntriesAsync(
        Guid[] personIds,
        DateOnly month,
        CancellationToken cancellationToken
    ) =>
        db
            .Entries.AsNoTracking()
            .Where(entry => personIds.Contains(entry.PersonId) && entry.MonthStart == month)
            .ToArrayAsync(cancellationToken);

    private async Task<HashSet<Guid>> ReadPeopleWithPendingOvertimeAsync(
        Guid[] personIds,
        ReportingDateRange range,
        CancellationToken cancellationToken
    ) =>
        (
            await db
                .OvertimeRequests.AsNoTracking()
                .Where(item =>
                    personIds.Contains(item.PersonId)
                    && (
                        item.AdjustmentMonth == range.StartsOn
                        || (
                            item.AdjustmentMonth == null
                            && item.Work.WorkDate >= range.StartsOn
                            && item.Work.WorkDate <= range.EndsOn
                        )
                    )
                    && item.EntryId != null
                    && item.Status == OvertimeStatus.Pending
                )
                .Select(item => item.PersonId)
                .Distinct()
                .ToArrayAsync(cancellationToken)
        ).ToHashSet();

    private static MonthlyClosureFacts ClosureFacts(
        ReportingCoverage coverage,
        bool hasPendingOvertime,
        bool hasPendingAbsenceAdjustments
    ) =>
        new(
            coverage.ExpectedHours,
            coverage.AcceptedAbsenceHours,
            otherRequiredReviewsComplete: !hasPendingAbsenceAdjustments,
            requiredOvertimeDecisionsComplete: !hasPendingOvertime,
            coverage.PendingLeaveHours,
            coverage.HasUnmappedAbsence
        );
}

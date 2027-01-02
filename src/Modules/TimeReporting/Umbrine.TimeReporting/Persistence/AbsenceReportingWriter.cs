using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting.Persistence;

/// <summary>Reconciles Personnel source revisions on the transaction owned by the host.</summary>
/// <remarks>
/// The one write that joins another module's transaction. Row security accepts it only while the
/// Personnel context that began it holds it open for the same organization, and only Personnel
/// may end it.
/// </remarks>
public sealed class AbsenceReportingWriter(
    IDbContextFactory<TimeReportingDbContext> contexts,
    IOrganizationAccess organizations,
    IProjectTimeReportingDirectory projects,
    TimeProvider clock
)
{
    /// <summary>Stores the latest source revision and any consequences for closed months atomically.</summary>
    public async Task RecordAsync(
        ReportableAbsence change,
        DbTransaction transaction,
        CancellationToken cancellationToken
    )
    {
        var connection = transaction.Connection
            ?? throw new InvalidOperationException(
                "Absence reporting requires an active transaction."
            );
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        db.Database.SetDbConnection(connection);
        await db.Database.UseTransactionAsync(transaction, cancellationToken);
        await ReportingPersonLock.AcquireAsync(db, change.PersonId, cancellationToken);

        if (change.Kind == AbsenceKind.Leave)
        {
            var entry = await db.LeaveEntries.SingleOrDefaultAsync(
                item => item.Id == change.Id,
                cancellationToken
            );
            if (entry is null)
                db.LeaveEntries.Add(new(db.OrganizationId, change));
            else
                entry.Apply(change);
        }

        if (change.Status != AbsenceStatus.Pending)
            await ReconcileAsync(db, change, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task ReconcileAsync(
        TimeReportingDbContext db,
        ReportableAbsence change,
        CancellationToken cancellationToken
    )
    {
        var closures = await db
            .MonthClosures.AsNoTracking()
            .Where(row => row.PersonId == change.PersonId)
            .ToArrayAsync(cancellationToken);
        if (closures.Length == 0)
            return;

        var previous = await db
            .AbsenceReconciliations.Where(row =>
                row.PersonId == change.PersonId && row.AbsenceId == change.Id
            )
            .ToArrayAsync(cancellationToken);
        var history = previous.ToLookup(row => row.OriginalMonth);
        var closedMonths = closures.Select(row => row.MonthStart).ToHashSet();
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, calendar.TimeZoneId).DateTime
        );
        var currentMonth = ReportingMonth.Containing(today).FirstDate;
        var accepted = change.Status is AbsenceStatus.Confirmed or AbsenceStatus.Reported;
        var category = AbsenceReporting.CategoryOf(change);
        var source = new TimeEntryAbsenceSource(change.Id, category, change.IsPaid);

        foreach (var closure in closures)
        {
            var saved = closure
                .Absences.Where(entry => entry.Source.AbsenceId == change.Id)
                .ToArray();
            var earlier = history[closure.MonthStart]
                .OrderByDescending(item => item.SourceVersion)
                .ToArray();
            var lastDay = closure.MonthStart.AddDays(
                DateTime.DaysInMonth(closure.MonthStart.Year, closure.MonthStart.Month) - 1
            );
            if (
                earlier.FirstOrDefault()?.SourceVersion >= change.Version
                || (
                    saved.Length == 0
                    && earlier.Length == 0
                    && (
                        !accepted
                        || change.Period.StartOn > lastDay
                        || (change.Period.EndOn ?? today) < closure.MonthStart
                    )
                )
            )
                continue;

            var settled = earlier.FirstOrDefault(row =>
                row.Status
                    is AbsenceReconciliationStatus.Applied
                        or AbsenceReconciliationStatus.Matched
            );
            var before = settled?.After
                ?? saved
                    .Where(entry =>
                        entry.Status == WorkEntryStatus.SourceAccepted
                        || (entry.Status == WorkEntryStatus.LeavePending && entry.IsProvisional)
                    )
                    .Select(ReconciledAbsenceDay.From)
                    .ToArray();
            foreach (var row in earlier)
                row.Supersede();

            var basis = closure.AbsenceBasis
                ?? await ReadBasisAsync(db, closure, calendar, cancellationToken);
            var recordedThrough = saved.Select(entry => entry.WorkDate).Append(today).Max();
            var starts = Math.Max(change.Period.StartOn.DayNumber, closure.MonthStart.DayNumber);
            var ends = Math.Min(
                (change.Period.EndOn ?? recordedThrough).DayNumber,
                lastDay.DayNumber
            );
            var attribution = before
                .FirstOrDefault(day => day.Source.Category == category)
                ?.Attribution
                ?? basis.Destinations.GetValueOrDefault(category);
            var after =
                accepted && starts <= ends
                    ? Enumerable
                        .Range(starts, ends - starts + 1)
                        .Select(DateOnly.FromDayNumber)
                        .Select(date => new ReconciledAbsenceDay(
                            date,
                            change.Period.Hours ?? basis.HoursOn(date),
                            source,
                            attribution
                        ))
                        .Where(day => day.Hours > 0)
                        .ToArray()
                    : [];
            var confirmProvisional =
                settled is null
                && accepted
                && (change.Kind == AbsenceKind.Leave || change.Period.EndOn is not null)
                && saved.Any(entry => entry.IsProvisional);

            var postingMonth =
                currentMonth > closure.MonthStart ? currentMonth : closure.MonthStart.AddMonths(1);
            while (closedMonths.Contains(postingMonth))
                postingMonth = postingMonth.AddMonths(1);

            var proposal = AbsenceReconciliation.Record(
                closure,
                change,
                postingMonth,
                before,
                after,
                confirmProvisional,
                now
            );
            if (proposal is not null)
                db.AbsenceReconciliations.Add(proposal);
        }
    }

    private async Task<ClosedAbsenceBasis> ReadBasisAsync(
        TimeReportingDbContext db,
        ReportingMonthClosure closure,
        WorkingCalendar calendar,
        CancellationToken cancellationToken
    )
    {
        var policy = (
            await db.Settings.AsNoTracking().SingleOrDefaultAsync(cancellationToken)
        )?.Policy
            ?? ReportingPolicy.Initial;
        var capacity = new CalendarWorkingHours(calendar, policy.WeeklyHoursFor(closure.PersonId));
        var destinations = await AbsenceReporting.ReadDestinationsAsync(
            projects,
            policy,
            cancellationToken
        );
        return ClosedAbsenceBasis.Capture(closure.MonthStart, capacity, destinations);
    }
}

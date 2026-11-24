using Microsoft.EntityFrameworkCore;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<TimeEntry> CreateAdjustmentAsync(
        DateOnly month,
        CreateHoursAdjustment request,
        CancellationToken cancellationToken
    )
    {
        var period = await ReadAdjustmentMonthAsync(month, cancellationToken);
        var person = await GetLinkedPersonAsync(cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(person.Id, month, cancellationToken);
        var report = RestorePeriod(person.Id, period);
        var details = await ReadAdjustmentDetailsAsync(
            report,
            request.OriginalEntryId,
            request.Hours,
            request.Reason,
            cancellationToken
        );
        report.RecordDraft(Guid.CreateVersion7(), details, CurrentActor());
        var row = TimeEntryRecord.Create(
            db.OrganizationId,
            person.Id,
            person.DisplayName,
            period,
            report.Entries.Single()
        );
        db.Entries.Add(row);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToOwnEntry(row);
    }

    public async Task<TimeEntry> ReviseAdjustmentAsync(
        DateOnly month,
        Guid entryId,
        ReviseHoursAdjustment request,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        var person = await GetLinkedPersonAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(person.Id, month, cancellationToken);
        var row =
            await OwnEntries(person.Id, month)
                .Include(entry => entry.History)
                .SingleOrDefaultAsync(entry => entry.Id == entryId, cancellationToken)
            ?? throw new TimeEntryNotFoundException();
        if (row.ReallocationId is not null)
            throw new TimeEntryConflictException();

        var originalId = row.Details.OriginalEntryId ?? throw new TimeEntryNotFoundException();
        row.EnsureVersion(request.ExpectedVersion);

        var report = RestorePeriod(person.Id, period, row);
        var details = await ReadAdjustmentDetailsAsync(
            report,
            originalId,
            request.Hours,
            request.Reason,
            cancellationToken,
            entryId
        );
        ApplyTransition(() => report.ReviseDraft(row.Id, details, CurrentActor()));
        row.Apply(report.Entries.Single());
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToOwnEntry(row);
    }

    private async Task<WorkEntryDetails> ReadAdjustmentDetailsAsync(
        PersonReportingMonth destination,
        Guid originalId,
        decimal hours,
        string? reason,
        CancellationToken cancellationToken,
        Guid? revisedId = null
    )
    {
        var (original, reference) = await ReadClosedWorkAsync(
            destination,
            originalId,
            cancellationToken
        );
        var details = WorkEntryDetails.Adjust(
            reference,
            original.Details.Attribution,
            hours,
            reason
        );
        var (netChange, sourceChange) = await ReadAdjustmentChangesAsync(
            original,
            revisedId,
            cancellationToken
        );
        PersonReportingMonth.EnsureValidCorrectedHours(
            original.Details.Hours,
            netChange,
            details.Hours
        );
        PersonReportingMonth.EnsureValidCorrectedHours(
            original.Details.Hours,
            sourceChange,
            details.Hours
        );

        return details;
    }

    private async Task<ReportingMonth> ReadAdjustmentMonthAsync(
        DateOnly month,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        if (month > ReportingMonth.Containing(await GetTodayAsync(cancellationToken)).FirstDate)
            throw new TimeReportingValidationException("time-reporting.adjustment.month-invalid");

        return period;
    }

    private async Task<(
        TimeEntryRecord Original,
        PriorPeriodAdjustmentReference Reference
    )> ReadClosedWorkAsync(
        PersonReportingMonth destination,
        Guid originalId,
        CancellationToken cancellationToken
    )
    {
        var original =
            await db
                .Entries.AsNoTracking()
                .SingleOrDefaultAsync(
                    row => row.Id == originalId && row.PersonId == destination.PersonId,
                    cancellationToken
                )
            ?? throw new TimeEntryNotFoundException();
        var closed = await FindMonthClosureAsync(
            destination.PersonId,
            original.MonthStart,
            cancellationToken
        );
        if (closed is null || original.MonthStart >= destination.Month.FirstDate)
            throw new TimeReportingValidationException("time-reporting.adjustment.month-invalid");

        var source = new PersonReportingMonth(
            db.OrganizationId,
            destination.PersonId,
            ReportingMonth.Containing(original.MonthStart),
            [original.Restore()],
            new(closed.ClosedByUserId, closed.ClosedAt)
        );
        PriorPeriodAdjustmentReference reference;
        try
        {
            reference = source.ReferenceClosedWork(originalId, destination);
        }
        catch (InvalidOperationException)
        {
            throw new TimeReportingValidationException(
                "time-reporting.adjustment.original-invalid"
            );
        }

        return (original, reference);
    }

    private async Task<(decimal NetChange, decimal SourceChange)> ReadAdjustmentChangesAsync(
        TimeEntryRecord original,
        Guid? excludeId,
        CancellationToken cancellationToken
    )
    {
        var related = await db
            .Entries.AsNoTracking()
            .Where(row =>
                row.PersonId == original.PersonId
                && row.Details.OriginalEntryId == original.Id
                && (
                    excludeId == null
                    || (
                        row.Id != excludeId
                        && (row.ReallocationId == null || row.ReallocationId != excludeId)
                    )
                )
            )
            .Select(row => new
            {
                row.Status,
                row.Details.Hours,
                row.ReallocationId,
            })
            .ToArrayAsync(cancellationToken);
        if (related.Any(row => row.Status != WorkEntryStatus.Approved))
            throw new TimeReportingValidationException("time-reporting.adjustment.in-progress");

        return (
            related.Sum(row => row.Hours),
            related.Where(row => row.ReallocationId == null || row.Hours < 0).Sum(row => row.Hours)
        );
    }
}

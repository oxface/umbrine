using Microsoft.EntityFrameworkCore;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<IReadOnlyList<TimeEntry>> ListProjectReviewsAsync(
        DateOnly month,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        var reviewer = await GetLinkedPersonAsync(cancellationToken);
        var projectIds = await projects.ListReviewedProjectIdsAsync(reviewer.Id, cancellationToken);
        if (projectIds.Count == 0)
            return [];

        var entries = await ReviewableEntries()
            .AsNoTracking()
            .Where(entry =>
                entry.MonthStart == period.FirstDate
                && projectIds.Contains(entry.Details.Attribution.ProjectId)
            )
            .Include(entry => entry.History)
            .OrderBy(entry => entry.Details.WorkDate)
            .ThenBy(entry => entry.Id)
            .ToArrayAsync(cancellationToken);

        return entries.Select(ToReviewedEntry).ToArray();
    }

    public async Task<TimeEntry> ApproveEntryAsync(
        Guid entryId,
        ApproveTimeEntry request,
        CancellationToken cancellationToken
    )
    {
        var row = await GetEntryForReviewAsync(entryId, request.ExpectedVersion, cancellationToken);
        var report = RestorePeriod(row.PersonId, ReportingMonth.Containing(row.MonthStart), row);
        ApplyTransition(() => report.ApproveEntry(entryId, CurrentActor()));

        row.Apply(report.Entries.Single());
        await SaveAsync(cancellationToken);

        return ToReviewedEntry(row);
    }

    public async Task<TimeEntry> ReturnEntryAsync(
        Guid entryId,
        ReturnTimeEntry request,
        CancellationToken cancellationToken
    )
    {
        var row = await GetEntryForReviewAsync(entryId, request.ExpectedVersion, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 2000)
            throw new TimeReportingValidationException(
                "time-reporting.entry.return-reason-invalid"
            );

        var report = RestorePeriod(row.PersonId, ReportingMonth.Containing(row.MonthStart), row);
        ApplyTransition(() => report.ReturnEntry(entryId, request.Reason, CurrentActor()));

        row.Apply(report.Entries.Single());
        await SaveAsync(cancellationToken);

        return ToReviewedEntry(row);
    }

    private IQueryable<TimeEntryRecord> ReviewableEntries() =>
        db.Entries.Where(entry =>
            entry.Status == WorkEntryStatus.Submitted || entry.Status == WorkEntryStatus.Approved
        );

    private async Task<TimeEntryRecord> GetEntryForReviewAsync(
        Guid entryId,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        var reviewer = await GetLinkedPersonAsync(cancellationToken);
        var row =
            await ReviewableEntries()
                .Include(entry => entry.History)
                .SingleOrDefaultAsync(entry => entry.Id == entryId, cancellationToken)
            ?? throw new TimeEntryNotFoundException();
        var reviewers = await projects.FindReviewersAsync(
            row.Details.Attribution.ProjectId,
            cancellationToken
        );
        if (reviewers is null || !reviewers.ConfiguredPersonIds().Contains(reviewer.Id))
            throw new TimeEntryNotFoundException();

        row.EnsureVersion(expectedVersion);
        return row;
    }
}

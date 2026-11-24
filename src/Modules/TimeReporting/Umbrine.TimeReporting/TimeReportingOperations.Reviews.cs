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
    ) =>
        (
            await ApproveEntriesAsync(
                new([new(entryId, request.ExpectedVersion)]),
                cancellationToken
            )
        ).Single();

    public async Task<IReadOnlyList<TimeEntry>> ApproveEntriesAsync(
        TimeEntryBatch request,
        CancellationToken cancellationToken
    )
    {
        var reviewer = await GetLinkedPersonAsync(cancellationToken);
        var ids = ReadEntrySelection(request);
        var projectsInScope = await projects.ListReviewedProjectIdsAsync(
            reviewer.Id,
            cancellationToken
        );
        var rows = await ReviewableEntries()
            .Where(row =>
                ids.Contains(row.Id) && projectsInScope.Contains(row.Details.Attribution.ProjectId)
            )
            .Include(row => row.History)
            .ToDictionaryAsync(row => row.Id, cancellationToken);
        if (rows.Count != ids.Length)
            throw new TimeEntryNotFoundException();

        foreach (var entry in request.Entries)
            rows[entry.EntryId].EnsureVersion(entry.ExpectedVersion);

        var actor = CurrentActor();
        foreach (var month in rows.Values.GroupBy(row => (row.PersonId, row.MonthStart)))
        {
            var report = RestorePeriod(
                month.Key.PersonId,
                ReportingMonth.Containing(month.Key.MonthStart),
                month.ToArray()
            );
            foreach (var row in month)
                ApplyTransition(() => report.ApproveEntry(row.Id, actor));

            foreach (var entry in report.Entries)
                rows[entry.Id].Apply(entry);
        }

        await SaveAsync(cancellationToken);

        return ids.Select(id => ToReviewedEntry(rows[id])).ToArray();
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

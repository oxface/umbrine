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

        var personIds = entries.Select(entry => entry.PersonId).Distinct().ToArray();
        var closedPeople = (
            await db
                .MonthClosures.AsNoTracking()
                .Where(row => row.MonthStart == month && personIds.Contains(row.PersonId))
                .Select(row => row.PersonId)
                .ToArrayAsync(cancellationToken)
        ).ToHashSet();
        return entries
            .Select(entry =>
                ToReviewedEntry(entry) with
                {
                    IsInClosedMonth = closedPeople.Contains(entry.PersonId),
                }
            )
            .ToArray();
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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (var personId in rows.Values.Select(row => row.PersonId).Distinct().Order())
            await LockPersonReportingAsync(personId, cancellationToken);

        foreach (var entry in request.Entries)
            rows[entry.EntryId].EnsureVersion(entry.ExpectedVersion);

        var actor = CurrentActor();
        foreach (var month in rows.Values.GroupBy(row => (row.PersonId, row.MonthStart)))
        {
            await RequireOpenMonthAsync(
                month.Key.PersonId,
                month.Key.MonthStart,
                cancellationToken
            );
            var report = RestorePeriod(
                month.Key.PersonId,
                ReportingMonth.Containing(month.Key.MonthStart),
                month.ToArray()
            );
            foreach (var row in month.OrderBy(row => row.Details.Hours).ThenBy(row => row.Id))
            {
                ApplyTransition(() => row.Apply(report.ApproveEntry(row.Id, actor)));
                if (row.Details.OriginalEntryId is not null)
                {
                    await RequestAdjustmentOvertimeAsync(row, actor, cancellationToken);
                    // Subsequent corrections in this batch must see the updated original-week total.
                    await SaveAsync(cancellationToken);
                }
            }
        }

        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(row.PersonId, row.MonthStart, cancellationToken);
        var report = RestorePeriod(row.PersonId, ReportingMonth.Containing(row.MonthStart), row);
        ApplyTransition(() => report.ReturnEntry(entryId, request.Reason, CurrentActor()));

        row.Apply(report.Entries.Single());
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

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

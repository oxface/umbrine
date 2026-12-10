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

        // Project only reviewer-visible history in the database, as ToReviewedEntry does in memory:
        // private draft and clarification saves and other projects' snapshots are never read.
        var rows = await ReviewableEntries()
            .AsNoTracking()
            .Where(entry =>
                entry.MonthStart == period.FirstDate
                && projectIds.Contains(entry.Details.Attribution.ProjectId)
            )
            .OrderBy(entry => entry.Details.WorkDate)
            .ThenBy(entry => entry.Id)
            .Select(entry => new
            {
                Entry = entry,
                History = entry
                    .History.Where(item =>
                        item.Action != WorkEntryAction.DraftSaved
                        && item.Action != WorkEntryAction.ClarificationSaved
                        && item.Details.Attribution.ProjectId == entry.Details.Attribution.ProjectId
                    )
                    .ToArray(),
            })
            .ToArrayAsync(cancellationToken);

        var personIds = rows.Select(row => row.Entry.PersonId).Distinct().ToArray();
        var closedPeople = (
            await db
                .MonthClosures.AsNoTracking()
                .Where(row => row.MonthStart == month && personIds.Contains(row.PersonId))
                .Select(row => row.PersonId)
                .ToArrayAsync(cancellationToken)
        ).ToHashSet();
        return rows.Select(row =>
                ToEntry(row.Entry, row.History) with
                {
                    IsInClosedMonth = closedPeople.Contains(row.Entry.PersonId),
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
        var ids = ReadEntrySelection(request);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var (rows, reviewerId) = await LoadLockedReviewEntriesAsync(ids, cancellationToken);
        if (rows.Values.Any(row => row.PersonId == reviewerId))
            throw new TimeEntryNotFoundException();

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
            var ordinary = month.Where(row => row.ReallocationId is null).ToArray();
            var report = RestorePeriod(
                month.Key.PersonId,
                ReportingMonth.Containing(month.Key.MonthStart),
                ordinary
            );
            foreach (var row in ordinary.OrderBy(row => row.Details.Hours).ThenBy(row => row.Id))
            {
                ApplyTransition(() => row.Apply(report.ApproveEntry(row.Id, actor)));
                if (row.Details.OriginalEntryId is not null)
                {
                    await RequestAdjustmentOvertimeAsync(row, actor, cancellationToken);
                    // Subsequent corrections in this batch must see the updated original-week total.
                    await SaveAsync(cancellationToken);
                }
            }

            foreach (
                var selection in month
                    .Where(row => row.ReallocationId != null)
                    .GroupBy(row => row.ReallocationId!.Value)
            )
            {
                var linked = await ReadReallocationAsync(
                    month.Key.PersonId,
                    month.Key.MonthStart,
                    selection.Key,
                    cancellationToken
                );
                var reallocation = linked.Restore();
                foreach (
                    var projectId in selection
                        .Select(row => row.Details.Attribution.ProjectId)
                        .Distinct()
                )
                    ApplyTransition(() => reallocation.ApproveProject(projectId, actor));

                linked.Apply(reallocation);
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
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var (rows, _) = await LoadLockedReviewEntriesAsync([entryId], cancellationToken);
        var row = rows[entryId];
        row.EnsureVersion(request.ExpectedVersion);
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 2000)
            throw new TimeReportingValidationException(
                "time-reporting.entry.return-reason-invalid"
            );

        await RequireOpenMonthAsync(row.PersonId, row.MonthStart, cancellationToken);
        if (row.ReallocationId is { } reallocationId)
        {
            var linked = await ReadReallocationAsync(
                row.PersonId,
                row.MonthStart,
                reallocationId,
                cancellationToken
            );
            var reallocation = linked.Restore();
            ApplyTransition(() => reallocation.Return(request.Reason, CurrentActor()));
            linked.Apply(reallocation);
        }
        else
        {
            var report = RestorePeriod(
                row.PersonId,
                ReportingMonth.Containing(row.MonthStart),
                row
            );
            ApplyTransition(() => report.ReturnEntry(entryId, request.Reason, CurrentActor()));
            row.Apply(report.Entries.Single());
        }

        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToReviewedEntry(row);
    }

    private IQueryable<TimeEntryRecord> ReviewableEntries() =>
        db.Entries.Where(entry =>
            entry.Status == WorkEntryStatus.Submitted || entry.Status == WorkEntryStatus.Approved
        );

    private async Task<(
        Dictionary<Guid, TimeEntryRecord> Rows,
        Guid ReviewerId
    )> LoadLockedReviewEntriesAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        var reviewer = await GetLinkedPersonAsync(cancellationToken);
        var projectsInScope = await projects.ListReviewedProjectIdsAsync(
            reviewer.Id,
            cancellationToken
        );
        var scope = ReviewableEntries()
            .Where(row =>
                ids.Contains(row.Id) && projectsInScope.Contains(row.Details.Attribution.ProjectId)
            );
        var owners = await scope.Select(row => row.PersonId).ToArrayAsync(cancellationToken);
        if (owners.Length != ids.Length)
            throw new TimeEntryNotFoundException();

        // Read tracked status and linked decisions only after acquiring their owners' locks.
        foreach (var personId in owners.Distinct().Order())
            await LockPersonReportingAsync(personId, cancellationToken);

        // A reviewer can lose or regain admission while waiting for the reporting locks.
        var currentReviewer = await GetLinkedPersonAsync(cancellationToken);
        if (
            currentReviewer.Id != reviewer.Id
            || currentReviewer.ReadmissionId != reviewer.ReadmissionId
        )
            throw new TimeEntryNotFoundException();

        projectsInScope = await projects.ListReviewedProjectIdsAsync(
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

        return (rows, currentReviewer.Id);
    }
}

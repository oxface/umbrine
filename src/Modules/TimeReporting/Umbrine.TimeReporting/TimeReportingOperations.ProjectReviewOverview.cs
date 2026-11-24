using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<ProjectReviewOverview> ListMyProjectReviewsAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        ProjectReviewOverviewFilter status,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var person = await GetLinkedPersonAsync(cancellationToken);
        var scope = await projects.ListReviewedProjectDesignationsAsync(
            person.Id,
            cancellationToken
        );

        return await ReadProjectReviewOverviewAsync(
            scope,
            period,
            anchorDate,
            status,
            null,
            page,
            cancellationToken
        );
    }

    public async Task<ProjectReviewOverview> ListOrganizationProjectReviewsAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        ProjectReviewOverviewFilter status,
        Guid? reviewerPersonId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await RequireCoverageViewerAsync(cancellationToken);
        var scope = await projects.ListReviewDesignationsAsync(cancellationToken);

        return await ReadProjectReviewOverviewAsync(
            scope,
            period,
            anchorDate,
            status,
            reviewerPersonId,
            page,
            cancellationToken
        );
    }

    private async Task<ProjectReviewOverview> ReadProjectReviewOverviewAsync(
        IReadOnlyList<ProjectReviewDesignation> scope,
        ReportingCoveragePeriod period,
        DateOnly? date,
        ProjectReviewOverviewFilter status,
        Guid? reviewerPersonId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        if (!Enum.IsDefined(status))
            throw new TimeReportingValidationException("time-reporting.coverage.issue-invalid");

        var checkpoint = await ReadCoveragePeriodAsync(period, date, cancellationToken);
        var projectIds = scope.Select(project => project.Id).ToArray();
        var activity = await ReadProjectReviewActivityAsync(
            projectIds,
            checkpoint.Range,
            period,
            cancellationToken
        );
        var reviewers = (await personnel.ListAsync(cancellationToken))
            .Where(person => person.UserId.HasValue && person.IsAvailable)
            .ToDictionary(
                person => person.Id,
                person => new ReportingReviewer(person.Id, person.DisplayName)
            );
        var rows = scope
            .Select(project =>
            {
                var totals = activity.GetValueOrDefault(project.Id);
                return new ProjectReviewOverviewRow(
                    project.Id,
                    project.Name,
                    project.CustomerAccountId,
                    project.Reviewers.PersonId is { } primary
                        ? reviewers.GetValueOrDefault(primary)
                        : null,
                    project.Reviewers.SubstitutePersonId is { } substitute
                        ? reviewers.GetValueOrDefault(substitute)
                        : null,
                    totals?.ApprovedHours ?? 0,
                    totals?.ApprovedAdjustments ?? 0,
                    totals?.PendingEntries ?? 0,
                    totals?.PendingHours ?? 0,
                    totals?.ReturnedEntries ?? 0,
                    totals?.OldestSubmittedAt
                );
            })
            .ToArray();
        var availableReviewers = rows.SelectMany(row =>
                new[] { row.PrimaryReviewer, row.SubstituteReviewer }
            )
            .OfType<ReportingReviewer>()
            .DistinctBy(reviewer => reviewer.PersonId)
            .OrderBy(reviewer => reviewer.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(reviewer => reviewer.PersonId)
            .ToArray();
        var byReviewer = rows.Where(row =>
                reviewerPersonId is null
                || row.PrimaryReviewer?.PersonId == reviewerPersonId
                || row.SubstituteReviewer?.PersonId == reviewerPersonId
            )
            .ToArray();
        var accountNames = scope.ToLookup(project => project.CustomerAccountId);
        var ordered = byReviewer
            .Where(row => MatchesOverviewFilter(row, status))
            .OrderBy(row => row.CustomerAccountId is null)
            .ThenBy(
                row => accountNames[row.CustomerAccountId].First().CustomerAccountName,
                StringComparer.OrdinalIgnoreCase
            )
            .ThenBy(row => row.CustomerAccountId)
            .ThenBy(row => row.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.ProjectId)
            .ToArray();
        var offset = Math.Min(
            page.Offset,
            Math.Max(0, ordered.Length - 1) / page.PageSize * page.PageSize
        );
        var pageRows = ordered.Skip(offset).Take(page.PageSize).ToArray();
        var accountRows = byReviewer.ToLookup(row => row.CustomerAccountId);
        var accounts = pageRows
            .Select(row => row.CustomerAccountId)
            .Distinct()
            .Select(accountId =>
            {
                var account = accountRows[accountId];
                return new AccountProjectReviewRollup(
                    accountId,
                    accountNames[accountId].First().CustomerAccountName,
                    account.Count(),
                    account.Count(project => project.Reviewed),
                    account.Sum(project => project.PendingEntries),
                    account.Sum(project => project.ReturnedEntries)
                );
            })
            .ToArray();

        return new(
            checkpoint.Today,
            checkpoint.Range.StartsOn,
            checkpoint.Range.EndsOn,
            checkpoint.Now,
            new(pageRows, offset / page.PageSize, page.PageSize, ordered.Length),
            accounts,
            availableReviewers,
            checkpoint.Deadline
        );
    }

    private Task<Dictionary<Guid, ProjectReviewActivity>> ReadProjectReviewActivityAsync(
        Guid[] projectIds,
        ReportingDateRange range,
        ReportingCoveragePeriod period,
        CancellationToken cancellationToken
    )
    {
        var firstMonth = ReportingMonth.Containing(range.StartsOn).FirstDate;
        var lastMonth = ReportingMonth.Containing(range.EndsOn).FirstDate;
        return db
            .Entries.AsNoTracking()
            .Where(entry =>
                projectIds.Contains(entry.Details.Attribution.ProjectId)
                && entry.MonthStart >= firstMonth
                && entry.MonthStart <= lastMonth
                && (
                    entry.Details.OriginalEntryId != null
                        ? period == ReportingCoveragePeriod.Month
                        : entry.Details.WorkDate >= range.StartsOn
                            && entry.Details.WorkDate <= range.EndsOn
                )
                && entry.Status != WorkEntryStatus.Draft
            )
            .GroupBy(entry => entry.Details.Attribution.ProjectId)
            .Select(group => new ProjectReviewActivity(
                group.Key,
                group.Sum(entry =>
                    entry.Status == WorkEntryStatus.Approved
                    && entry.Details.OriginalEntryId == null
                        ? entry.Details.Hours
                        : 0
                ),
                group.Count(entry =>
                    entry.Status == WorkEntryStatus.Approved
                    && entry.Details.OriginalEntryId != null
                ),
                group.Count(entry => entry.Status == WorkEntryStatus.Submitted),
                group.Sum(entry =>
                    entry.Status == WorkEntryStatus.Submitted
                    && entry.Details.OriginalEntryId == null
                        ? entry.Details.Hours
                        : 0
                ),
                group.Count(entry => entry.Status == WorkEntryStatus.Returned),
                group.Min(entry =>
                    entry.Status == WorkEntryStatus.Submitted
                        ? entry
                            .History.Where(item => item.Action == WorkEntryAction.Submitted)
                            .Max(item => (DateTimeOffset?)item.ActedAt)
                        : null
                )
            ))
            .ToDictionaryAsync(row => row.ProjectId, cancellationToken);
    }

    private static bool MatchesOverviewFilter(
        ProjectReviewOverviewRow row,
        ProjectReviewOverviewFilter status
    ) =>
        status switch
        {
            ProjectReviewOverviewFilter.NeedsAttention => row.PendingEntries > 0
                || row.ReturnedEntries > 0
                || row.MissingReviewer,
            ProjectReviewOverviewFilter.AwaitingApproval => row.PendingEntries > 0,
            ProjectReviewOverviewFilter.AwaitingResubmission => row.ReturnedEntries > 0,
            ProjectReviewOverviewFilter.MissingReviewer => row.MissingReviewer,
            ProjectReviewOverviewFilter.NoSubmissions => row.NoSubmissions,
            ProjectReviewOverviewFilter.Reviewed => row.Reviewed,
            _ => true,
        };

    private sealed record ProjectReviewActivity(
        Guid ProjectId,
        decimal ApprovedHours,
        int ApprovedAdjustments,
        int PendingEntries,
        decimal PendingHours,
        int ReturnedEntries,
        DateTimeOffset? OldestSubmittedAt
    );
}

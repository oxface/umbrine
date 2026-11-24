using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<ProjectReportingCoverage> GetProjectAsync(
        Guid? projectId,
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var reviewer = await GetLinkedPersonAsync(cancellationToken);
        var reviewed = await projects.ListReviewedProjectsAsync(reviewer.Id, cancellationToken);
        var available = reviewed
            .Select(project => new ReportingCoverageProject(project.Id, project.Name))
            .ToArray();
        var project = projectId is { } requested
            ? available.SingleOrDefault(project => project.Id == requested)
                ?? throw new ProjectNotFoundException()
            : available.FirstOrDefault();

        var checkpoint = await ReadCoveragePeriodAsync(period, anchorDate, cancellationToken);
        var range = checkpoint.Range;
        var rows = project is null
            ? []
            : await MeasureProjectCoverageAsync(project.Id, checkpoint, cancellationToken);
        var offset = Math.Min(
            page.Offset,
            Math.Max(0, rows.Length - 1) / page.PageSize * page.PageSize
        );

        return new(
            available,
            project?.Id,
            checkpoint.Today,
            range.StartsOn,
            range.EndsOn,
            checkpoint.Deadline,
            new(
                rows.Sum(row => row.Hours.ApprovedHours),
                rows.Sum(row => row.Hours.AwaitingApprovalHours),
                rows.Sum(row => row.Hours.LateSubmittedHours)
            ),
            new(
                rows.Skip(offset).Take(page.PageSize).ToArray(),
                offset / page.PageSize,
                page.PageSize,
                rows.Length
            )
        );
    }

    private async Task<PersonProjectReportingCoverage[]> MeasureProjectCoverageAsync(
        Guid projectId,
        CoveragePeriod checkpoint,
        CancellationToken cancellationToken
    )
    {
        var range = checkpoint.Range;
        var firstMonth = ReportingMonth.Containing(range.StartsOn).FirstDate;
        var lastMonth = ReportingMonth.Containing(range.EndsOn).FirstDate;
        var cutoff = checkpoint.ElapsedCutoff;
        var submitted = await ReviewableEntries()
            .AsNoTracking()
            .Where(entry =>
                entry.Details.Attribution.ProjectId == projectId
                && entry.MonthStart >= firstMonth
                && entry.MonthStart <= lastMonth
                && entry.Details.OriginalEntryId == null
                && entry.Details.WorkDate >= range.StartsOn
                && entry.Details.WorkDate <= range.EndsOn
            )
            .GroupBy(entry => entry.PersonId)
            .Select(group => new
            {
                PersonId = group.Key,
                RecordedName = group.Max(entry => entry.PersonName),
                Approved = group.Sum(entry =>
                    entry.Status == WorkEntryStatus.Approved ? entry.Details.Hours : 0
                ),
                AwaitingApproval = group.Sum(entry =>
                    entry.Status == WorkEntryStatus.Submitted ? entry.Details.Hours : 0
                ),
                Late = group.Sum(entry =>
                    cutoff != null
                    && entry
                        .History.Where(item => item.Action == WorkEntryAction.Submitted)
                        .Max(item => (DateTimeOffset?)item.ActedAt) > cutoff
                        ? entry.Details.Hours
                        : 0
                ),
            })
            .ToDictionaryAsync(row => row.PersonId, cancellationToken);
        var assigned = await projects.ListAssignedPersonIdsAsync(
            projectId,
            range.StartsOn,
            range.EndsOn,
            cancellationToken
        );
        var participants = assigned.Concat(submitted.Keys).ToHashSet();
        var names = (await personnel.ListAsync(cancellationToken))
            .Where(person => participants.Contains(person.Id))
            .ToDictionary(person => person.Id, person => person.DisplayName);

        return participants
            .Select(id =>
            {
                var hours = submitted.GetValueOrDefault(id);
                var name = names.GetValueOrDefault(id) ?? hours?.RecordedName;
                return name is null
                    ? null
                    : new PersonProjectReportingCoverage(
                        id,
                        name,
                        new(hours?.Approved ?? 0, hours?.AwaitingApproval ?? 0, hours?.Late ?? 0)
                    );
            })
            .OfType<PersonProjectReportingCoverage>()
            .OrderBy(person => person.PersonName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(person => person.PersonId)
            .ToArray();
    }
}

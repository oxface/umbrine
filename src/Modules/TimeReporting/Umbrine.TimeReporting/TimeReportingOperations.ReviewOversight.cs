using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<ProjectReviewOversight> ListProjectReviewExceptionsAsync(
        ProjectReviewIssue issue,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await RequireCoverageViewerAsync(cancellationToken);
        if (!Enum.IsDefined(issue))
            throw new TimeReportingValidationException("time-reporting.coverage.issue-invalid");

        var designations = await projects.ListReviewDesignationsAsync(cancellationToken);
        var availableReviewers = (await personnel.ListAsync(cancellationToken))
            .Where(person => person.UserId.HasValue && person.IsAvailable)
            .ToDictionary(person => person.Id, person => person.DisplayName);
        var pending = await db
            .Entries.AsNoTracking()
            .Where(entry => entry.Status == WorkEntryStatus.Submitted)
            .GroupBy(entry => entry.Details.Attribution.ProjectId)
            .Select(group => new
            {
                ProjectId = group.Key,
                Count = group.Count(),
                OldestSubmission = group.Min(entry =>
                    entry
                        .History.Where(item => item.Action == WorkEntryAction.Submitted)
                        .OrderByDescending(item => item.Position)
                        .Select(item => (DateTimeOffset?)item.ActedAt)
                        .FirstOrDefault()
                ),
            })
            .ToDictionaryAsync(row => row.ProjectId, cancellationToken);
        var submitters = await db
            .Entries.AsNoTracking()
            .Where(entry => entry.Status == WorkEntryStatus.Submitted)
            .GroupBy(entry => new { entry.Details.Attribution.ProjectId, entry.PersonId })
            .Select(group => new
            {
                group.Key.ProjectId,
                group.Key.PersonId,
                Count = group.Count(),
            })
            .ToDictionaryAsync(
                row => (row.ProjectId, row.PersonId),
                row => row.Count,
                cancellationToken
            );

        var exceptions = designations
            .Select(project =>
            {
                var backlog = pending.GetValueOrDefault(project.Id);
                var soleReviewer = SoleReviewer(project.Reviewers);
                return new ProjectReviewExceptionRow(
                    project.Id,
                    project.Name,
                    project.Reviewers.PersonId is { } primary
                        ? availableReviewers.GetValueOrDefault(primary)
                        : null,
                    project.Reviewers.SubstitutePersonId is { } substitute
                        ? availableReviewers.GetValueOrDefault(substitute)
                        : null,
                    backlog?.Count ?? 0,
                    backlog?.OldestSubmission,
                    soleReviewer is { } sole ? submitters.GetValueOrDefault((project.Id, sole)) : 0
                );
            })
            .Where(project => project.MissingReviewer || project.PendingEntries > 0)
            .ToArray();
        var visible = exceptions
            .Where(project =>
                issue switch
                {
                    ProjectReviewIssue.Pending => project.PendingEntries > 0,
                    ProjectReviewIssue.MissingReviewer => project.MissingReviewer,
                    ProjectReviewIssue.AwaitingReviewerDesignation =>
                        project.AwaitsReviewerDesignation,
                    _ => true,
                }
            )
            .OrderByDescending(project =>
                (project.MissingReviewer || project.AwaitsReviewerDesignation)
                && project.PendingEntries > 0
            )
            .ThenBy(project => project.OldestSubmittedAt ?? DateTimeOffset.MaxValue)
            .ThenBy(project => project.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(project => project.ProjectId)
            .ToArray();
        var offset = Math.Min(
            page.Offset,
            Math.Max(0, visible.Length - 1) / page.PageSize * page.PageSize
        );

        return new(
            clock.GetUtcNow(),
            exceptions.Sum(project => project.PendingEntries),
            exceptions.Count(project => project.PendingEntries > 0),
            exceptions.Count(project => project.MissingReviewer),
            new(
                visible.Skip(offset).Take(page.PageSize).ToArray(),
                offset / page.PageSize,
                page.PageSize,
                visible.Length
            ),
            exceptions.Count(project => project.AwaitsReviewerDesignation)
        );
    }
}

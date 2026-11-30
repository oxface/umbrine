using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    private async Task<Dictionary<Guid, TimeEntryReviewRoute>> ReadOwnEntryReviewRoutesAsync(
        Guid personId,
        TimeEntryRecord[] ownEntries,
        CancellationToken cancellationToken
    )
    {
        var pending = ownEntries
            .Where(entry =>
                entry.Details.OriginalEntryId is null
                && entry.Status
                    is WorkEntryStatus.Draft
                        or WorkEntryStatus.Submitted
                        or WorkEntryStatus.Returned
            )
            .ToArray();
        if (pending.Length == 0)
            return [];

        var assignments = (
            await projects.ListAssignedReportingProjectsAsync(
                personId,
                pending.Min(entry => entry.Details.WorkDate),
                pending.Max(entry => entry.Details.WorkDate),
                cancellationToken
            )
        ).ToDictionary(project => project.Id);
        var permitted = pending
            .Where(entry =>
                assignments.TryGetValue(entry.Details.Attribution.ProjectId, out var project)
                && project.Windows.Any(window =>
                    window.StartsOn <= entry.Details.WorkDate
                    && entry.Details.WorkDate <= window.EndsOn
                )
            )
            .ToArray();
        var routes = await ReadReviewRoutesAsync(
            permitted.Select(entry => entry.Details.Attribution.ProjectId),
            cancellationToken
        );
        return permitted
            .Where(entry => routes.ContainsKey(entry.Details.Attribution.ProjectId))
            .ToDictionary(entry => entry.Id, entry => routes[entry.Details.Attribution.ProjectId]);
    }

    private async Task<Dictionary<Guid, TimeEntryReviewRoute>> ReadReviewRoutesAsync(
        IEnumerable<Guid> projectIds,
        CancellationToken cancellationToken
    )
    {
        var ids = projectIds.Distinct().ToArray();
        if (ids.Length == 0)
            return [];

        var designations = await projects.ListReviewersAsync(ids, cancellationToken);
        var names = (await personnel.ListAsync(cancellationToken))
            .Where(person => person.UserId is not null && person.IsAvailable)
            .ToDictionary(person => person.Id, person => person.DisplayName);
        return designations.ToDictionary(
            project => project.Key,
            project => new TimeEntryReviewRoute(
                project.Value.PersonId is { } primary ? names.GetValueOrDefault(primary) : null,
                project.Value.SubstitutePersonId is { } substitute
                    ? names.GetValueOrDefault(substitute)
                    : null
            )
        );
    }
}

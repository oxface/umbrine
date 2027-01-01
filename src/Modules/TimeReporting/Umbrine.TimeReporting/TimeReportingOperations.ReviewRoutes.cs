using Umbrine.Projects.Contracts;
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

    /// <summary>Finds submitted entries that only their own reporter could review.</summary>
    /// <remarks>A reviewer cannot approve their own time, so work reported by a project's only
    /// available reviewer waits until a catalogue manager designates another one.</remarks>
    private async Task<HashSet<Guid>> ReadEntriesAwaitingReviewerDesignationAsync(
        IEnumerable<TimeEntryRecord> entries,
        CancellationToken cancellationToken
    )
    {
        var submitted = entries.Where(entry => entry.Status == WorkEntryStatus.Submitted).ToArray();
        var soleReviewers = await ReadSoleReviewersAsync(
            submitted.Select(entry => entry.Details.Attribution.ProjectId),
            cancellationToken
        );
        return submitted
            .Where(entry =>
                soleReviewers.TryGetValue(entry.Details.Attribution.ProjectId, out var reviewer)
                && reviewer == entry.PersonId
            )
            .Select(entry => entry.Id)
            .ToHashSet();
    }

    /// <summary>Reads the one available reviewer of each project that has exactly one.</summary>
    private async Task<Dictionary<Guid, Guid>> ReadSoleReviewersAsync(
        IEnumerable<Guid> projectIds,
        CancellationToken cancellationToken
    )
    {
        var ids = projectIds.Distinct().ToArray();
        if (ids.Length == 0)
            return [];

        return SoleReviewers(await projects.ListReviewersAsync(ids, cancellationToken));
    }

    /// <summary>Reads the one available reviewer of every project in the organization that has exactly one.</summary>
    private async Task<Dictionary<Guid, Guid>> ListSoleReviewersAsync(
        CancellationToken cancellationToken
    )
    {
        var designations = await projects.ListReviewDesignationsAsync(cancellationToken);
        return SoleReviewers(
            designations.Select(project => KeyValuePair.Create(project.Id, project.Reviewers))
        );
    }

    private static Dictionary<Guid, Guid> SoleReviewers(
        IEnumerable<KeyValuePair<Guid, ProjectTimeReportReviewer>> designations
    ) =>
        designations
            .Select(project => (project.Key, Reviewer: SoleReviewer(project.Value)))
            .Where(project => project.Reviewer is not null)
            .ToDictionary(project => project.Key, project => project.Reviewer!.Value);

    private static Guid? SoleReviewer(ProjectTimeReportReviewer reviewers)
    {
        var available = new[] { reviewers.PersonId, reviewers.SubstitutePersonId }
            .OfType<Guid>()
            .Distinct()
            .ToArray();
        return available.Length == 1 ? available[0] : null;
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

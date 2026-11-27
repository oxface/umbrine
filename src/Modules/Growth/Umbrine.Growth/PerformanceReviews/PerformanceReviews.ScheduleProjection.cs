using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    private async Task<IReadOnlyList<PerformanceReviewScheduleEntry>> ScheduleEntriesAsync(
        PersonnelDirectoryEntry[] subjects,
        ReviewRecurrenceSettings settings,
        CancellationToken cancellationToken
    )
    {
        if (subjects.Length == 0)
            return [];

        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZoneId);
        DateOnly LocalDate(DateTimeOffset instant) =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

        var today = LocalDate(clock.GetUtcNow());
        var ids = subjects.Select(x => x.Id).ToArray();
        var rules = settings.CareerLevels.ToDictionary(
            x => x.CareerLevel,
            StringComparer.OrdinalIgnoreCase
        );
        var lookupAssignments = settings.Enabled || rules.Values.Any(x => x.Enabled);
        var assignments = lookupAssignments
            ? await personProfiles.CurrentForPeopleAsync(ids, today, cancellationToken)
            : null;
        var cadenceChoices = await db
            .ReviewCadenceChoices.AsNoTracking()
            .Where(x => ids.Contains(x.PersonId))
            .ToDictionaryAsync(x => x.PersonId, cancellationToken);
        var meetingPlans = await db
            .ReviewMeetingPlans.AsNoTracking()
            .Where(x => ids.Contains(x.PersonId) && x.PlannedOn != null)
            .ToDictionaryAsync(x => x.PersonId, x => x.PlannedOn, cancellationToken);

        var reviews = db
            .PerformanceReviews.IgnoreAutoIncludes()
            .AsNoTracking()
            .Where(x => ids.Contains(x.PersonId));
        var completions = await reviews
            .Where(x => x.State == PerformanceReviewState.Closed && x.ClosedAt != null)
            .GroupBy(x => x.PersonId)
            .Select(group => new
            {
                PersonId = group.Key,
                ClosedAt = group.Max(x => x.ClosedAt)!.Value,
            })
            .ToDictionaryAsync(x => x.PersonId, x => LocalDate(x.ClosedAt), cancellationToken);
        var draftsAndActive = await reviews
            .Where(x =>
                x.State != PerformanceReviewState.Closed
                && x.State != PerformanceReviewState.Cancelled
            )
            .OrderBy(x => x.State == PerformanceReviewState.Draft)
            .ThenByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.PersonId,
                x.Id,
                x.State,
            })
            .ToArrayAsync(cancellationToken);
        var openByPerson = draftsAndActive
            .GroupBy(x => x.PersonId)
            .ToDictionary(x => x.Key, x => x.First());
        var firstTargets = await db
            .FirstReviewTargets.AsNoTracking()
            .Where(x => ids.Contains(x.PersonId))
            .ToDictionaryAsync(x => x.PersonId, cancellationToken);

        return subjects
            .Select(person =>
            {
                var last = completions.TryGetValue(person.Id, out var closedOn)
                    ? (DateOnly?)closedOn
                    : null;
                var first = firstTargets.GetValueOrDefault(person.Id);
                var open = openByPerson.GetValueOrDefault(person.Id);
                var choice = cadenceChoices.GetValueOrDefault(person.Id);
                var cadence = ResolveCadence(
                    settings.Policy,
                    rules,
                    assignments?.GetValueOrDefault(person.Id) ?? [],
                    choice?.AssignmentId
                );
                var policy = cadence.Policy;
                var targetOn = policy.Enabled ? policy.TargetOn(last, first?.TargetOn) : null;
                var prepareOn = targetOn is { } target ? policy.PrepareOn(target) : (DateOnly?)null;
                return new PerformanceReviewScheduleEntry(
                    new(person.Id, person.Slug, person.DisplayName),
                    last,
                    last is null ? first?.TargetOn : null,
                    first?.Version ?? 0,
                    targetOn,
                    prepareOn,
                    ScheduleStatus(open?.State, targetOn, prepareOn, today),
                    open?.Id,
                    policy.Enabled,
                    cadence.CareerLevel,
                    cadence.Assignments,
                    cadence.SelectedId,
                    choice?.Version ?? 0,
                    cadence.RequiresChoice,
                    meetingPlans.GetValueOrDefault(person.Id)
                );
            })
            .ToArray();
    }

    private static PerformanceReviewScheduleStatus ScheduleStatus(
        PerformanceReviewState? openState,
        DateOnly? targetOn,
        DateOnly? prepareOn,
        DateOnly today
    )
    {
        if (openState == PerformanceReviewState.Draft)
            return PerformanceReviewScheduleStatus.InPreparation;
        if (openState is not null)
            return PerformanceReviewScheduleStatus.InReview;
        if (targetOn is null)
            return PerformanceReviewScheduleStatus.Unscheduled;
        if (today > targetOn)
            return PerformanceReviewScheduleStatus.Overdue;

        return today >= prepareOn
            ? PerformanceReviewScheduleStatus.PreparationDue
            : PerformanceReviewScheduleStatus.Upcoming;
    }
}

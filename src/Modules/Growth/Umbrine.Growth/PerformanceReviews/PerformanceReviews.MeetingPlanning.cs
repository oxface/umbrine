using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<ReviewMeetingCalendar> CalendarAsync(
        DateOnly? month,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        var roster = await AssignedReviewPeopleAsync(user, cancellationToken);
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var today = ReviewLocalDate(clock.GetUtcNow(), calendar);
        var selected = month ?? today;
        var start = new DateOnly(selected.Year, selected.Month, 1);
        var end = new DateOnly(
            selected.Year,
            selected.Month,
            DateTime.DaysInMonth(selected.Year, selected.Month)
        );
        var subjects = roster.ToDictionary(x => x.Id);
        var ids = subjects.Keys.ToArray();
        var plans = await db
            .ReviewMeetingPlans.AsNoTracking()
            .Where(x => ids.Contains(x.PersonId) && x.PlannedOn >= start && x.PlannedOn <= end)
            .OrderBy(x => x.PlannedOn)
            .ThenBy(x => x.PersonId)
            .ToArrayAsync(cancellationToken);

        return new(
            start,
            today,
            plans
                .Select(plan =>
                {
                    var person = subjects[plan.PersonId];
                    return new ReviewCalendarMeeting(
                        new(person.Id, person.Slug, person.DisplayName),
                        plan.PlannedOn!.Value
                    );
                })
                .ToArray()
        );
    }

    public async Task<ReviewMeetingPreview> PreviewMeetingsAsync(
        PreviewReviewMeetings request,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var days = ReviewWorkingDays(request.Window, calendar);
        var subjects = await MeetingSubjectsAsync(user, request.PersonSlugs, cancellationToken);
        var ids = subjects.Select(x => x.Id).ToArray();
        var settings = await ReadRecurrenceSettingsAsync(cancellationToken);
        var entries = await ScheduleEntriesAsync(subjects, settings, cancellationToken);
        var plans = await db
            .ReviewMeetingPlans.AsNoTracking()
            .Where(x => ids.Contains(x.PersonId))
            .ToDictionaryAsync(x => x.PersonId, cancellationToken);
        var booked = await BookedReviewDaysAsync(user, request.Window, [], cancellationToken);
        var occupancy = days.ToDictionary(date => date, date => booked.GetValueOrDefault(date));
        var availableDays = days.Select(date => new ReviewMeetingDay(date, occupancy[date]))
            .ToArray();
        var proposals = new List<ReviewMeetingProposal>();

        foreach (
            var entry in entries
                .OrderBy(x => x.TargetOn is null)
                .ThenBy(x => x.TargetOn)
                .ThenBy(x => x.Person.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Person.PersonId)
        )
        {
            var existing = plans.GetValueOrDefault(entry.Person.PersonId);
            DateOnly? suggestion;
            if (
                existing?.PlannerUserId == user
                && existing.PlannedOn is { } date
                && occupancy.ContainsKey(date)
            )
            {
                suggestion = date;
            }
            else
            {
                suggestion = days.Cast<DateOnly?>()
                    .FirstOrDefault(day => occupancy[day!.Value] < request.Window.DailyCapacity);
                if (suggestion is { } available)
                    occupancy[available]++;
            }

            proposals.Add(
                new(
                    entry.Person,
                    entry.TargetOn,
                    existing?.PlannedOn,
                    suggestion,
                    existing?.Version ?? 0
                )
            );
        }

        return new(proposals, availableDays);
    }

    public async Task<ReviewMeetingCalendar> SaveMeetingsAsync(
        SaveReviewMeetings request,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var days = ReviewWorkingDays(request.Window, calendar).ToHashSet();
        if (request.Meetings.Any(x => !days.Contains(x.PlannedOn)))
            throw new GrowthValidationException("growth.review-meetings.working-day-required");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var lockKey = $"review-meetings:{db.RequiredOrganization:D}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
            cancellationToken
        );
        var subjects = await MeetingSubjectsAsync(
            user,
            request.Meetings.Select(x => x.PersonSlug).ToArray(),
            cancellationToken
        );
        var ids = subjects.Select(x => x.Id).Order().ToArray();
        foreach (var id in ids)
            await LockReviewPersonAsync(id, cancellationToken);

        var booked = await BookedReviewDaysAsync(user, request.Window, ids, cancellationToken);
        if (
            request
                .Meetings.GroupBy(x => x.PlannedOn)
                .Any(group =>
                    group.Count() + booked.GetValueOrDefault(group.Key)
                    > request.Window.DailyCapacity
                )
        )
            throw new GrowthValidationException("growth.review-meetings.capacity");

        var existing = await db
            .ReviewMeetingPlans.Where(x => ids.Contains(x.PersonId))
            .ToDictionaryAsync(x => x.PersonId, cancellationToken);
        var peopleBySlug = subjects.ToDictionary(x => x.Slug, StringComparer.Ordinal);
        foreach (var placement in request.Meetings)
        {
            var personId = peopleBySlug[placement.PersonSlug].Id;
            var current = existing.GetValueOrDefault(personId);
            var plan = current ?? new ReviewMeetingPlan(db.RequiredOrganization, personId);
            plan.Place(user, placement.PlannedOn, placement.ExpectedVersion);
            if (current is null)
                db.ReviewMeetingPlans.Add(plan);

            audit.Stage(
                "review-meeting-plan",
                personId,
                plan.Version,
                "review.meeting-planned",
                new { plan.PlannedOn, plan.PlannerUserId }
            );
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await CalendarAsync(request.Meetings.Min(x => x.PlannedOn), cancellationToken);
    }

    private async Task<PersonnelDirectoryEntry[]> MeetingSubjectsAsync(
        Guid user,
        IReadOnlyList<string> personSlugs,
        CancellationToken cancellationToken
    )
    {
        if (
            personSlugs.Count is 0 or > 100
            || personSlugs.Distinct(StringComparer.Ordinal).Count() != personSlugs.Count
        )
            throw new GrowthValidationException("growth.review-meetings.invalid-selection");

        var roster = await AssignedReviewPeopleAsync(user, cancellationToken);
        var included = personSlugs.ToHashSet(StringComparer.Ordinal);
        var subjects = roster.Where(x => included.Contains(x.Slug)).ToArray();
        if (subjects.Length != included.Count)
            throw new GrowthNotFoundException();

        return subjects;
    }

    private Task<Dictionary<DateOnly, int>> BookedReviewDaysAsync(
        Guid user,
        ReviewMeetingWindow window,
        Guid[] excludedPeople,
        CancellationToken cancellationToken
    ) =>
        db
            .ReviewMeetingPlans.AsNoTracking()
            .Where(x =>
                x.PlannerUserId == user
                && x.PlannedOn >= window.StartsOn
                && x.PlannedOn <= window.EndsOn
                && !excludedPeople.Contains(x.PersonId)
            )
            .GroupBy(x => x.PlannedOn)
            .Select(group => new { Date = group.Key!.Value, Booked = group.Count() })
            .ToDictionaryAsync(x => x.Date, x => x.Booked, cancellationToken);

    private DateOnly[] ReviewWorkingDays(ReviewMeetingWindow window, WorkingCalendar calendar)
    {
        var length = window.EndsOn.DayNumber - window.StartsOn.DayNumber + 1;
        if (
            window.StartsOn < ReviewLocalDate(clock.GetUtcNow(), calendar)
            || length is < 1 or > 366
            || window.DailyCapacity is < 1 or > 50
        )
            throw new GrowthValidationException("growth.review-meetings.invalid-window");

        var holidays = calendar
            .Holidays.Select(x => x.Date)
            .Concat(calendar.Holidays.Select(x => x.ObservedOn).OfType<DateOnly>())
            .ToHashSet();
        return Enumerable
            .Range(window.StartsOn.DayNumber, length)
            .Select(DateOnly.FromDayNumber)
            .Where(date =>
                calendar.WorkingDays.Contains(date.DayOfWeek) && !holidays.Contains(date)
            )
            .ToArray();
    }

    private async Task CompletePlannedReviewMeetingAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var plan = await db.ReviewMeetingPlans.SingleOrDefaultAsync(
            x => x.PersonId == personId,
            cancellationToken
        );
        if (plan?.PlannedOn is null)
            return;

        plan.Complete();
        audit.Stage(
            "review-meeting-plan",
            personId,
            plan.Version,
            "review.meeting-completed",
            new { plan.PlannedOn }
        );
    }

    private static DateOnly ReviewLocalDate(DateTimeOffset date, WorkingCalendar calendar) =>
        DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(date, calendar.TimeZoneId).DateTime
        );
}

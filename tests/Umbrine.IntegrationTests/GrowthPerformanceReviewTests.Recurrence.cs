using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_ReviewPreparationReminder_RespectsLocalDateDraftsAndCurrentHr()
    {
        var setup = await SetupAsync();
        var clock = new ReviewScheduleClock(new(2030, 2, 28, 7, 59, 0, TimeSpan.Zero));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        await using var substitute = fixture.Services(
            setup.First,
            setup.Organization,
            clock: clock
        );
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        var otherSchedule = substitute.GetRequiredService<IPerformanceReviewRecurrence>();
        var calendar = hr.GetRequiredService<IOrganizationAccess>();
        var prior = await calendar.GetWorkingCalendarAsync(Token);
        await calendar.SaveWorkingCalendarAsync(
            new("America/Los_Angeles", prior.WorkingDays.ToArray(), [], prior.Version),
            Token
        );
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            setup.First,
            new(PerformanceReviewPermissions.Prepare, true, 0),
            Token
        );

        var suggested = await schedule.SettingsAsync(Token);
        Assert.False(suggested.Enabled);
        var trackingOnly = Assert.Single(
            (await schedule.ListScheduleAsync(new(0, 25), Token)).Items
        );
        Assert.Equal(PerformanceReviewScheduleStatus.Unscheduled, trackingOnly.Status);
        Assert.Null(trackingOnly.LastClosedOn);
        Assert.Null(trackingOnly.TargetOn);
        Assert.Null(trackingOnly.PrepareOn);
        Assert.Empty(
            (await hr.GetRequiredService<IMyGrowthInbox>().ListAsync(new(0, 25), Token)).Items
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            schedule.SaveSettingsAsync(new(true, 12, 1, suggested.Version), Token)
        );
        await grants.ChangeAsync(
            setup.Hr,
            new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
            Token
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            schedule.SaveSettingsAsync(new(true, 6, 7, suggested.Version), Token)
        );
        var settings = await schedule.SaveSettingsAsync(new(true, 12, 1, suggested.Version), Token);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            schedule.SaveSettingsAsync(new(true, 6, 1, suggested.Version), Token)
        );

        var person = setup.Person.Slug;
        var first = await schedule.GetScheduleAsync(person, Token);
        Assert.Equal(PerformanceReviewScheduleStatus.Unscheduled, first.Status);
        var targetOn = new DateOnly(2030, 3, 31);
        first = await schedule.SaveFirstTargetAsync(
            person,
            new(targetOn, first.FirstTargetVersion),
            Token
        );
        Assert.Equal(new DateOnly(2030, 2, 28), first.PrepareOn);
        Assert.Equal(PerformanceReviewScheduleStatus.Upcoming, first.Status);
        var inbox = hr.GetRequiredService<IMyGrowthInbox>();
        var otherInbox = substitute.GetRequiredService<IMyGrowthInbox>();
        Assert.DoesNotContain(
            (await inbox.ListAsync(new(0, 25), Token)).Items,
            IsPreparationReminder
        );

        clock.Now = clock.Now.AddMinutes(1);
        var reminder = Assert.Single((await inbox.ListAsync(new(0, 1), Token)).Items);
        Assert.Equal(person, reminder.Preparation!.PersonSlug);
        Assert.Equal(targetOn, reminder.Preparation.TargetOn);
        Assert.False(reminder.Preparation.IsOverdue);
        Assert.DoesNotContain(
            (await otherInbox.ListAsync(new(0, 25), Token)).Items,
            IsPreparationReminder
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            otherSchedule.PrepareScheduledReviewAsync(person, Token)
        );

        await using var parallel = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        var draftIds = await Task.WhenAll(
            schedule.PrepareScheduledReviewAsync(person, Token),
            parallel
                .GetRequiredService<IPerformanceReviewRecurrence>()
                .PrepareScheduledReviewAsync(person, Token)
        );
        Assert.Equal(draftIds[0], draftIds[1]);
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        var draft = Assert.Single((await reviews.ListAsync(new(0, 25), Token)).Items);
        Assert.Equal(PerformanceReviewState.Draft, draft.State);
        Assert.Equal(
            PerformanceReviewScheduleStatus.InPreparation,
            (await schedule.GetScheduleAsync(person, Token)).Status
        );
        Assert.DoesNotContain(
            (await inbox.ListAsync(new(0, 25), Token)).Items,
            IsPreparationReminder
        );
        var detail = await reviews.GetAsync(draft.Id, Token);
        await reviews.CancelAsync(draft.Id, new(detail.Version, "Reschedule preparation"), Token);

        clock.Now = new(2030, 4, 2, 0, 0, 0, TimeSpan.Zero);
        var people = hr.GetRequiredService<IPeople>();
        var current = await people.GetAsync(person, Token);
        current = await people.ChangeResponsibleHrAsync(
            person,
            new(setup.Hr, false, current.Version),
            Token
        );
        await people.ChangeResponsibleHrAsync(
            person,
            new(setup.First, true, current.Version),
            Token
        );
        Assert.DoesNotContain(
            (await inbox.ListAsync(new(0, 25), Token)).Items,
            IsPreparationReminder
        );
        reminder = Assert.Single(
            (await otherInbox.ListAsync(new(0, 25), Token)).Items,
            IsPreparationReminder
        );
        Assert.Equal(targetOn, reminder.Preparation!.TargetOn);
        Assert.True(reminder.Preparation.IsOverdue);
        await schedule.SaveSettingsAsync(new(false, 12, 1, settings.Version), Token);
        var paused = await otherSchedule.GetScheduleAsync(person, Token);
        Assert.Equal(PerformanceReviewScheduleStatus.Unscheduled, paused.Status);
        Assert.Equal(targetOn, paused.FirstTargetOn);
        Assert.Null(paused.TargetOn);
        Assert.DoesNotContain(
            (await otherInbox.ListAsync(new(0, 25), Token)).Items,
            IsPreparationReminder
        );
    }

    [Fact]
    public async Task Unit_ReviewSchedule_AnchorsToLatestApprovedLocalClosure()
    {
        var setup = await SetupAsync();
        var clock = new ReviewScheduleClock(new(2030, 3, 16, 0, 30, 0, TimeSpan.Zero));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        var calendar = hr.GetRequiredService<IOrganizationAccess>();
        var prior = await calendar.GetWorkingCalendarAsync(Token);
        await calendar.SaveWorkingCalendarAsync(
            new("America/Los_Angeles", prior.WorkingDays.ToArray(), [], prior.Version),
            Token
        );
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                setup.Hr,
                new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
                Token
            );
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        await schedule.SaveSettingsAsync(new(true, 12, 1, 0), Token);
        var person = setup.Person.Slug;
        await schedule.SaveFirstTargetAsync(person, new(new DateOnly(2030, 3, 31), 0), Token);

        var full = await StartAsync(setup);
        await AssessAsync(setup, full.Id, Content(setup, "Full review"));
        await CloseAsync(setup, full.Id, Content(setup, "Confirmed"), clock);
        var first = await schedule.GetScheduleAsync(person, Token);
        Assert.Equal(new DateOnly(2030, 3, 15), first.LastClosedOn);
        Assert.Equal(new DateOnly(2031, 3, 15), first.TargetOn);
        Assert.Equal(new DateOnly(2031, 2, 15), first.PrepareOn);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            schedule.SaveFirstTargetAsync(
                person,
                new(new DateOnly(2030, 4, 1), first.FirstTargetVersion),
                Token
            )
        );

        clock.Now = new(2030, 6, 15, 18, 0, 0, TimeSpan.Zero);
        var partial = await StartAsync(setup, isPartial: true);
        var active = await schedule.GetScheduleAsync(person, Token);
        Assert.Equal(PerformanceReviewScheduleStatus.InReview, active.Status);
        await AssessAsync(setup, partial.Id, Content(setup, "Early partial review"));
        await CloseAsync(setup, partial.Id, Content(setup, "Confirmed"), clock);

        var later = await StartAsync(setup);
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        await reviews.CancelAsync(later.Id, new(later.Version, "Cancelled follow-up"), Token);
        var next = await schedule.GetScheduleAsync(person, Token);
        Assert.Equal(new DateOnly(2030, 6, 15), next.LastClosedOn);
        Assert.Equal(new DateOnly(2031, 6, 15), next.TargetOn);
        Assert.Equal(new DateOnly(2031, 5, 15), next.PrepareOn);
        Assert.Equal(PerformanceReviewScheduleStatus.Upcoming, next.Status);
    }

    private static bool IsPreparationReminder(GrowthInboxItem item) =>
        item.Action == GrowthInboxAction.PreparePerformanceReview;

    private sealed class ReviewScheduleClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

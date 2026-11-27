using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_CareerLevelCadence_UsesChosenEffectiveAssignmentAndTrackingOverride()
    {
        var setup = await SetupAsync();
        var clock = new ReviewScheduleClock(new(2030, 6, 15, 18, 0, 0, TimeSpan.Zero));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            setup.Hr,
            new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
            Token
        );
        await grants.ChangeAsync(
            setup.Hr,
            new(PersonnelPermissions.AssignJobProfile, true, 0),
            Token
        );
        var profiles = hr.GetRequiredService<ITargetProfiles>();
        async Task<string> PublishAsync(string title)
        {
            var draft = await profiles.CreateAsync(Token);
            var configured = await profiles.SaveDraftAsync(
                draft.Slug,
                new(new(title, "Expectations", "", [new(setup.Skill, 1, "basic")]), draft.Version),
                Token
            );
            return (await profiles.PublishAsync(draft.Slug, configured.Version, Token)).Slug;
        }

        var person = setup.Person.Slug;
        var assignments = hr.GetRequiredService<IPersonJobProfiles>();
        var junior = await PublishAsync("Engineering");
        var senior = await PublishAsync("Architecture");
        var positions = await assignments.AssignAsync(
            person,
            new(
                setup.Person.Version,
                junior,
                1,
                "Engineer",
                "Junior",
                new(2026, 1, 1),
                null,
                "Current engineering assignment"
            ),
            Token
        );
        positions = await assignments.AssignAsync(
            person,
            new(
                positions.Version,
                senior,
                1,
                "Architect",
                "Senior",
                new(2026, 1, 1),
                null,
                "Concurrent architecture assignment"
            ),
            Token
        );
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            schedule.SaveSettingsAsync(
                new(true, 12, 1, 0, [new("Junior", true, 6, 1), new(" junior ", true, 6, 1)]),
                Token
            )
        );
        await schedule.SaveSettingsAsync(
            new(true, 12, 1, 0, [new("junior", true, 6, 1), new("Senior", false, 12, 1)]),
            Token
        );

        var initial = await schedule.GetScheduleAsync(person, Token);
        Assert.True(initial.NeedsCadenceAssignment);
        Assert.False(initial.CadenceEnabled);
        Assert.Equal(2, initial.CadenceAssignments.Count);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            schedule.ChooseCadenceAssignmentAsync(
                person,
                new(Guid.NewGuid(), initial.CadenceChoiceVersion),
                Token
            )
        );
        var juniorAssignment = positions.Assignments.Single(x => x.CareerLevel == "Junior");
        var selected = await schedule.ChooseCadenceAssignmentAsync(
            person,
            new(juniorAssignment.Id, initial.CadenceChoiceVersion),
            Token
        );
        Assert.True(selected.CadenceEnabled);
        Assert.Equal("Junior", selected.CareerLevel);

        var review = await StartAsync(setup);
        await AssessAsync(setup, review.Id, Content(setup, "Level cadence"));
        await CloseAsync(setup, review.Id, Content(setup, "Confirmed"), clock);
        var recurring = await schedule.GetScheduleAsync(person, Token);
        Assert.Equal(new DateOnly(2030, 12, 15), recurring.TargetOn);
        Assert.Equal(new DateOnly(2030, 11, 15), recurring.PrepareOn);

        var seniorAssignment = positions.Assignments.Single(x => x.CareerLevel == "Senior");
        var tracking = await schedule.ChooseCadenceAssignmentAsync(
            person,
            new(seniorAssignment.Id, recurring.CadenceChoiceVersion),
            Token
        );
        Assert.False(tracking.CadenceEnabled);
        Assert.Null(tracking.TargetOn);
        Assert.Equal(new DateOnly(2030, 6, 15), tracking.LastClosedOn);
        await assignments.EndAsync(
            person,
            seniorAssignment.Id,
            new(positions.Version, new(2030, 6, 14), "Architecture ended"),
            Token
        );
        var resolved = await schedule.GetScheduleAsync(person, Token);
        Assert.Equal("Junior", resolved.CareerLevel);
        Assert.True(resolved.CadenceEnabled);
    }

    [Fact]
    public async Task Unit_ReviewMeetingBatch_SkipsHolidaysRevalidatesCapacityAndSavesAdjustedDates()
    {
        var setup = await SetupAsync();
        var clock = new ReviewScheduleClock(new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        var people = hr.GetRequiredService<IPeople>();
        async Task<PersonDetail> AddAssignedAsync(string name)
        {
            var person = await people.CreateAsync(new(name, null), Token);
            person = await people.ApplyAsync(person.Slug, person.Version, Token);
            return await people.ChangeResponsibleHrAsync(
                person.Slug,
                new(setup.Hr, true, person.Version),
                Token
            );
        }

        var second = await AddAssignedAsync("Second employee");
        var booked = await AddAssignedAsync("Existing meeting");
        var organization = hr.GetRequiredService<IOrganizationAccess>();
        var calendar = await organization.GetWorkingCalendarAsync(Token);
        await organization.SaveWorkingCalendarAsync(
            new(
                "UTC",
                calendar.WorkingDays.ToArray(),
                [new(new(2030, 1, 6), "Holiday", new(2030, 1, 7))],
                calendar.Version
            ),
            Token
        );
        var planner = hr.GetRequiredService<IPerformanceReviewMeetings>();
        var window = new ReviewMeetingWindow(new(2030, 1, 7), new(2030, 1, 14), 1);
        await planner.SaveMeetingsAsync(new(window, [new(booked.Slug, new(2030, 1, 8), 0)]), Token);

        var preview = await planner.PreviewMeetingsAsync(
            new([setup.Person.Slug, second.Slug], window),
            Token
        );
        Assert.DoesNotContain(
            preview.AvailableDays,
            day => day.Date.Day == 7 || day.Date.Day is 12 or 13
        );
        Assert.Equal(1, Assert.Single(preview.AvailableDays, day => day.Date.Day == 8).Booked);
        Assert.Equal(new DateOnly(2030, 1, 9), preview.Meetings[0].SuggestedOn);
        Assert.Equal(new DateOnly(2030, 1, 10), preview.Meetings[1].SuggestedOn);
        Assert.All(preview.Meetings, meeting => Assert.Null(meeting.TargetOn));

        var firstSlug = preview.Meetings[0].Person.PersonSlug;
        var secondSlug = preview.Meetings[1].Person.PersonSlug;
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            planner.SaveMeetingsAsync(new(window, [new(firstSlug, new(2030, 1, 7), 0)]), Token)
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            planner.SaveMeetingsAsync(new(window, [new(firstSlug, new(2030, 1, 8), 0)]), Token)
        );
        Assert.Single((await planner.CalendarAsync(window.StartsOn, Token)).Meetings);
        var saved = await planner.SaveMeetingsAsync(
            new(
                window,
                [new(firstSlug, new(2030, 1, 11), 0), new(secondSlug, new(2030, 1, 14), 0)]
            ),
            Token
        );
        Assert.Equal(3, saved.Meetings.Count);
        Assert.Equal(
            new DateOnly(2030, 1, 11),
            Assert.Single(saved.Meetings, x => x.Person.PersonSlug == firstSlug).PlannedOn
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            planner.SaveMeetingsAsync(new(window, [new(firstSlug, new(2030, 1, 10), 0)]), Token)
        );
        var entry = await hr.GetRequiredService<IPerformanceReviewRecurrence>()
            .GetScheduleAsync(firstSlug, Token);
        Assert.Null(entry.TargetOn);
        Assert.Equal(new DateOnly(2030, 1, 11), entry.PlannedMeetingOn);

        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(setup.First, new(PerformanceReviewPermissions.Prepare, true, 0), Token);
        await using var unassigned = fixture.Services(
            setup.First,
            setup.Organization,
            clock: clock
        );
        var outside = unassigned.GetRequiredService<IPerformanceReviewMeetings>();
        Assert.Empty((await outside.CalendarAsync(window.StartsOn, Token)).Meetings);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            outside.PreviewMeetingsAsync(new([firstSlug], window), Token)
        );
    }
}

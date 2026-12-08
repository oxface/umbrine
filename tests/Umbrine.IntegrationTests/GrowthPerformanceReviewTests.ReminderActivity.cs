using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task ReviewPreparationReminder_TargetRecordedAfterPrepareDate_IsDatedWhenRecorded()
    {
        var setup = await SetupAsync();
        var clock = new ReviewScheduleClock(WholeSecond(DateTimeOffset.UtcNow).AddDays(1));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                setup.Hr,
                new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
                Token
            );
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        await schedule.SaveSettingsAsync(new(true, 12, 1, 0), Token);
        var planned = await schedule.SaveFirstTargetAsync(
            setup.Person.Slug,
            new(DateOnly.FromDateTime(clock.Now.UtcDateTime).AddDays(45), 0),
            Token
        );
        var notifications = hr.GetRequiredService<IMyGrowthNotifications>();

        // Assignment and target both predate the preparation date, which keeps dating the reminder.
        var prepareAt = StartOfUtcDay(planned.PrepareOn!.Value);
        clock.Now = prepareAt.AddDays(2).AddHours(12);
        var due = Assert.Single(await notifications.ListCurrentAsync(Token));
        Assert.Equal(GrowthNotificationKind.PreparationDue, due.Key.Kind);
        Assert.Equal(prepareAt, due.ActivityAt);

        clock.Now = clock.Now.AddHours(1);
        var recordedAt = clock.Now;
        var moved = await schedule.SaveFirstTargetAsync(
            setup.Person.Slug,
            new(
                DateOnly.FromDateTime(recordedAt.UtcDateTime).AddDays(-3),
                planned.FirstTargetVersion
            ),
            Token
        );
        Assert.True(StartOfUtcDay(moved.PrepareOn!.Value) < recordedAt);
        clock.Now = recordedAt.AddMinutes(5);
        var overdue = Assert.Single(await notifications.ListCurrentAsync(Token));
        Assert.True(overdue.Preparation!.IsOverdue);
        Assert.Equal(recordedAt, overdue.ActivityAt);
    }

    [Fact]
    public async Task ReviewPreparationReminder_HrAssignedAfterEmailBoundary_IsCoveredByEmailTarget()
    {
        var setup = await SetupAsync();
        var boundary = await EmailBoundaryAsync(setup.First, setup.Organization);
        var clock = new ReviewScheduleClock(WholeSecond(boundary).AddDays(-61));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            setup.Hr,
            new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
            Token
        );
        await grants.ChangeAsync(
            setup.First,
            new(PerformanceReviewPermissions.Prepare, true, 0),
            Token
        );
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        await schedule.SaveSettingsAsync(new(true, 12, 1, 0), Token);
        var target = await schedule.SaveFirstTargetAsync(
            setup.Person.Slug,
            new(DateOnly.FromDateTime(clock.Now.UtcDateTime).AddDays(20), 0),
            Token
        );
        var prepareAt = StartOfUtcDay(target.PrepareOn!.Value);

        clock.Now = WholeSecond(boundary).AddHours(1);
        var assignedAt = clock.Now;
        var people = hr.GetRequiredService<IPeople>();
        var person = await people.GetAsync(setup.Person.Slug, Token);
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(setup.First, true, person.Version),
            Token
        );
        clock.Now = assignedAt.AddHours(1);
        await using var preparer = fixture.Services(setup.First, setup.Organization, clock: clock);
        var reminder = Assert.Single(
            await preparer.GetRequiredService<IMyGrowthNotifications>().ListCurrentAsync(Token)
        );

        var email = await EmailTargetAsync(setup.First, setup.Organization);
        Assert.Equal(GrowthNotificationKind.PreparationDue, reminder.Key.Kind);
        Assert.False(email.Covers(prepareAt));
        Assert.Equal(assignedAt, reminder.ActivityAt);
        Assert.True(email.Covers(reminder.ActivityAt));
    }

    [Fact]
    public async Task ProbationEndReminder_ExtensionRecordedAfterPrepareDate_IsDatedWhenRecorded()
    {
        var setup = await SetupAsync();
        var preset = await CreateProbationPresetAsync(setup);
        var clock = new ReviewScheduleClock(WholeSecond(DateTimeOffset.UtcNow).AddDays(1));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        var cases = hr.GetRequiredService<IProbations>();
        var startOn = DateOnly.FromDateTime(clock.Now.UtcDateTime).AddDays(-60);
        var probation = await cases.ApplyPresetAsync(
            new(setup.Person.Slug, preset.Id, preset.Version, startOn, setup.First),
            Token
        );
        var notices = hr.GetRequiredService<IMyProbationNotifications>();

        // The case and HR assignment predate the preparation date, which keeps dating the reminder.
        var endOn = probation.Case.EndOn;
        clock.Now = StartOfUtcDay(endOn.AddDays(-12)).AddHours(12);
        var approaching = Assert.Single(await notices.ListCurrentAsync(Token));
        Assert.Equal(ProbationNotificationKind.EndApproaching, approaching.Key.Kind);
        Assert.Equal(StartOfUtcDay(endOn.AddDays(-14)), approaching.ActivityAt);

        clock.Now = StartOfUtcDay(endOn.AddDays(5)).AddHours(9);
        var extendedAt = clock.Now;
        var extended = await cases.ExtendAsync(
            probation.Case.Id,
            new(endOn.AddDays(10), "Extend the plan", probation.Version),
            Token
        );
        clock.Now = extendedAt.AddMinutes(5);
        var replacement = Assert.Single(await notices.ListCurrentAsync(Token));
        Assert.Equal(extended.Case.EndOn, replacement.EndOn);
        Assert.True(StartOfUtcDay(extended.Case.EndOn.AddDays(-14)) < extendedAt);
        Assert.Equal(extendedAt, replacement.ActivityAt);
    }

    [Fact]
    public async Task ProbationEndReminder_HrAssignedAfterEmailBoundary_IsCoveredByEmailTarget()
    {
        var setup = await SetupAsync();
        var preset = await CreateProbationPresetAsync(setup);
        var boundary = await EmailBoundaryAsync(setup.First, setup.Organization);
        var clock = new ReviewScheduleClock(WholeSecond(boundary).AddDays(-60));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(setup.First, new(ProbationPermissions.Prepare, true, 0), Token);
        var probation = await hr.GetRequiredService<IProbations>()
            .ApplyPresetAsync(
                new(
                    setup.Person.Slug,
                    preset.Id,
                    preset.Version,
                    DateOnly.FromDateTime(clock.Now.UtcDateTime).AddDays(-85),
                    setup.Second
                ),
                Token
            );
        var prepareAt = StartOfUtcDay(probation.Case.EndOn.AddDays(-14));

        clock.Now = WholeSecond(boundary).AddHours(1);
        var assignedAt = clock.Now;
        var people = hr.GetRequiredService<IPeople>();
        var person = await people.GetAsync(setup.Person.Slug, Token);
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(setup.First, true, person.Version),
            Token
        );
        clock.Now = assignedAt.AddHours(1);
        await using var preparer = fixture.Services(setup.First, setup.Organization, clock: clock);
        var reminder = Assert.Single(
            await preparer.GetRequiredService<IMyProbationNotifications>().ListCurrentAsync(Token)
        );

        var email = await EmailTargetAsync(setup.First, setup.Organization);
        Assert.Equal(ProbationNotificationKind.EndApproaching, reminder.Key.Kind);
        Assert.False(email.Covers(prepareAt));
        Assert.Equal(assignedAt, reminder.ActivityAt);
        Assert.True(email.Covers(reminder.ActivityAt));
    }

    private async Task<DateTimeOffset> EmailBoundaryAsync(Guid user, Guid organization)
    {
        await using var global = fixture.Services(user, null);
        await global
            .GetRequiredService<INotificationAudience>()
            .RecordVerifiedEmailAsync(user, $"{user:N}@example.test", Token);
        return (await EmailTargetAsync(user, organization)).EmailSince;
    }

    private async Task<NotificationEmailTarget> EmailTargetAsync(Guid user, Guid organization)
    {
        await using var global = fixture.Services(user, null);
        var target = await global
            .GetRequiredService<INotificationAudience>()
            .FindEmailTargetAsync(organization, user, Token);
        Assert.NotNull(target);
        return target;
    }

    private static DateTimeOffset StartOfUtcDay(DateOnly date) =>
        new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private static DateTimeOffset WholeSecond(DateTimeOffset value) =>
        value.AddTicks(-(value.UtcTicks % TimeSpan.TicksPerSecond));
}

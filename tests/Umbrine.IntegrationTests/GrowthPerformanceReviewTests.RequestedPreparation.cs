using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_RequestedReviewPreparation_ReusesTheOpenScheduledDraft()
    {
        var setup = await SetupAsync();
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var employee = fixture.Services(setup.Employee, setup.Organization);
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        var assigned = hr.GetRequiredService<IPerformanceReviewRequests>();
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        var own = employee.GetRequiredService<IPerformanceReviewRequests>();
        var page = new PageRequest(0, 25);
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                setup.Hr,
                new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
                Token
            );
        var settings = await schedule.SettingsAsync(Token);
        await schedule.SaveSettingsAsync(new(true, 12, 1, settings.Version), Token);
        var entry = await schedule.GetScheduleAsync(setup.Person.Slug, Token);
        await schedule.SaveFirstTargetAsync(
            setup.Person.Slug,
            new(new(2031, 3, 31), entry.FirstTargetVersion),
            Token
        );
        var scheduled = await schedule.PrepareScheduledReviewAsync(setup.Person.Slug, Token);

        var request = await own.SubmitAsync(new("Review recent delivery work"), Token);
        var prepared = await assigned.PrepareRequestedReviewAsync(request.Id, Token);

        Assert.Equal(scheduled, prepared);
        Assert.Equal(scheduled, Assert.Single((await reviews.ListAsync(page, Token)).Items).Id);
        var linked = Assert.Single((await assigned.ListAssignedAsync(page, Token)).Items);
        Assert.Equal(PerformanceReviewRequestStatus.InPreparation, linked.Status);
        Assert.Equal(scheduled, linked.ReviewId);
        Assert.Equal(
            PerformanceReviewRequestStatus.InPreparation,
            Assert.Single((await own.ListOwnAsync(page, Token)).Requests.Items).Status
        );
        Assert.Equal(prepared, await assigned.PrepareRequestedReviewAsync(request.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            GetAsync(setup, setup.Employee, prepared)
        );
    }

    [Fact]
    public async Task Unit_RequestedReviewPreparation_ReusesTheOpenManualDraft()
    {
        var setup = await SetupAsync();
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var employee = fixture.Services(setup.Employee, setup.Organization);
        var assigned = hr.GetRequiredService<IPerformanceReviewRequests>();
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        var page = new PageRequest(0, 25);
        var manual = await reviews.CreateAsync(new(setup.Person.Slug), Token);

        var request = await employee
            .GetRequiredService<IPerformanceReviewRequests>()
            .SubmitAsync(new(""), Token);
        var prepared = await assigned.PrepareRequestedReviewAsync(request.Id, Token);

        Assert.Equal(manual.Id, prepared);
        Assert.Equal(manual.Id, Assert.Single((await reviews.ListAsync(page, Token)).Items).Id);
        Assert.Equal(
            PerformanceReviewRequestStatus.InPreparation,
            Assert.Single((await assigned.ListAssignedAsync(page, Token)).Items).Status
        );
    }

    [Fact]
    public async Task Unit_RequestedReviewPreparation_WithAnActiveReview_IsRefusedWithoutADraft()
    {
        var setup = await SetupAsync();
        var active = await StartAsync(setup);
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var employee = fixture.Services(setup.Employee, setup.Organization);
        var assigned = hr.GetRequiredService<IPerformanceReviewRequests>();
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        var own = employee.GetRequiredService<IPerformanceReviewRequests>();
        var page = new PageRequest(0, 25);

        var request = await own.SubmitAsync(new("Another review while one is running"), Token);
        var refused = await Assert.ThrowsAsync<GrowthValidationException>(() =>
            assigned.PrepareRequestedReviewAsync(request.Id, Token)
        );

        Assert.Equal("growth.review.already-active", refused.Code);
        Assert.Equal(active.Id, Assert.Single((await reviews.ListAsync(page, Token)).Items).Id);
        Assert.Equal(
            PerformanceReviewRequestStatus.AwaitingHr,
            Assert.Single((await assigned.ListAssignedAsync(page, Token)).Items).Status
        );
        Assert.DoesNotContain(
            (
                await employee.GetRequiredService<IMyGrowthNotifications>().ListAsync(page, Token)
            ).Items,
            notice => notice.Key.Kind == GrowthNotificationKind.ReviewRequestInPreparation
        );

        // HR can still decline the request once the active review makes it moot.
        var declined = await assigned.DeclineAsync(
            request.Id,
            new("A review is already running"),
            Token
        );
        Assert.Equal(PerformanceReviewRequestStatus.Declined, declined.Status);
    }
}

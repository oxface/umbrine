using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_ReviewPreparationEmail_RetriesWithSameIdAndDeliversOncePerRecipient()
    {
        var setup = await SetupAsync();
        var clock = new ReviewScheduleClock(new(2030, 3, 3, 12, 0, 0, TimeSpan.Zero));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        await using var replica = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        await using var employee = fixture.Services(
            setup.Employee,
            setup.Organization,
            clock: clock
        );
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            setup.Hr,
            new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
            Token
        );
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        await schedule.SaveSettingsAsync(new(true, 12, 1, 0), Token);
        var targetOn = new DateOnly(2030, 3, 1);
        await schedule.SaveFirstTargetAsync(setup.Person.Slug, new(targetOn, 0), Token);

        var notifications = hr.GetRequiredService<IMyReviewNotifications>();
        var notification = Assert.Single((await notifications.ListAsync(new(), Token)).Items);
        Assert.False(notification.IsRead);
        var key = notification.Key;
        Assert.Equal(ReviewNotificationKind.PreparationDue, key.Kind);
        Assert.Equal(targetOn, notification.DueOn);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            employee.GetRequiredService<IMyReviewNotifications>().MarkReadAsync(key, Token)
        );

        var first = hr.GetRequiredService<IReviewNotificationEmailDelivery>();
        var second = replica.GetRequiredService<IReviewNotificationEmailDelivery>();
        var attempts = new List<ReviewNotificationEmail>();
        await first.DeliverAsync(
            (email, _) =>
            {
                attempts.Add(email);
                return Task.FromResult(false);
            },
            Token
        );

        Task<bool> Accept(ReviewNotificationEmail email, CancellationToken cancellationToken)
        {
            lock (attempts)
                attempts.Add(email);

            return Task.FromResult(true);
        }

        await second.DeliverAsync(Accept, Token);
        Assert.Single(attempts);
        await notifications.MarkReadAsync(key, Token);
        Assert.True(Assert.Single((await notifications.ListAsync(new(), Token)).Items).IsRead);
        Assert.Contains(
            (await hr.GetRequiredService<IMyGrowthInbox>().ListAsync(new(), Token)).Items,
            IsPreparationReminder
        );

        clock.Now = clock.Now.AddMinutes(1);
        await Task.WhenAll(first.DeliverAsync(Accept, Token), second.DeliverAsync(Accept, Token));
        Assert.Equal(2, attempts.Count);
        Assert.Equal(attempts[0], attempts[1]);
        Assert.Equal(setup.Person.Slug, attempts[1].Notice.Preparation!.PersonSlug);
        await first.DeliverAsync(Accept, Token);
        Assert.Equal(2, attempts.Count);

        await schedule.PrepareScheduledReviewAsync(setup.Person.Slug, Token);
        Assert.Empty((await notifications.ListAsync(new(), Token)).Items);
        await first.DeliverAsync(Accept, Token);
        Assert.Equal(2, attempts.Count);
    }

    [Fact]
    public async Task Unit_ReviewDecisionNotices_TrackEachHandoffAndPublishOnlyApprovedResults()
    {
        var setup = await SetupAsync();
        var review = await StartAsync(setup);
        var content = Content(setup, "Verified work");
        await AssessAsync(setup, review.Id, content);

        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var employee = fixture.Services(setup.Employee, setup.Organization);
        var decisions = hr.GetRequiredService<IPerformanceReviews>();
        var assigned = hr.GetRequiredService<IMyReviewNotifications>();
        var personal = employee.GetRequiredService<IMyReviewNotifications>();
        var initial = Assert.Single((await assigned.ListAsync(new(), Token)).Items);
        Assert.Equal(ReviewNotificationKind.ConsolidationAssigned, initial.Key.Kind);
        await assigned.MarkReadAsync(initial.Key, Token);

        review = await decisions.GetAsync(review.Id, Token);
        var saved = await decisions.SaveConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version, content),
            Token
        );
        var afterSave = Assert.Single((await assigned.ListAsync(new(), Token)).Items);
        Assert.Equal(initial.Key, afterSave.Key);
        Assert.True(afterSave.IsRead);

        var pending = await decisions.SubmitConsolidationAsync(
            review.Id,
            new(saved.Version, saved.Consolidation!.Version),
            Token
        );
        var approval = Assert.Single((await assigned.ListAsync(new(), Token)).Items);
        Assert.Equal(ReviewNotificationKind.ApprovalRequested, approval.Key.Kind);
        Assert.Empty((await personal.ListAsync(new(), Token)).Items);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            personal.MarkReadAsync(approval.Key, Token)
        );

        var returned = await decisions.DecideAsync(
            review.Id,
            new(pending.Version, pending.Consolidation!.Version, false, "Clarify the conclusion"),
            Token
        );
        var revision = Assert.Single((await assigned.ListAsync(new(), Token)).Items);
        Assert.Equal(ReviewNotificationKind.ConsolidationAssigned, revision.Key.Kind);
        Assert.NotEqual(initial.Key, revision.Key);
        Assert.False(revision.IsRead);

        pending = await decisions.SubmitConsolidationAsync(
            review.Id,
            new(returned.Version, returned.Consolidation!.Version),
            Token
        );
        Assert.NotEqual(
            approval.Key,
            Assert.Single((await assigned.ListAsync(new(), Token)).Items).Key
        );
        await decisions.DecideAsync(
            review.Id,
            new(pending.Version, pending.Consolidation!.Version, true, ""),
            Token
        );

        Assert.Empty((await assigned.ListAsync(new(), Token)).Items);
        var result = Assert.Single((await personal.ListAsync(new(), Token)).Items);
        Assert.Equal(ReviewNotificationKind.ResultReleased, result.Key.Kind);
        Assert.Equal(review.Id, result.ReviewId);
        await personal.MarkReadAsync(result.Key, Token);
        Assert.True(Assert.Single((await personal.ListAsync(new(), Token)).Items).IsRead);
    }
}

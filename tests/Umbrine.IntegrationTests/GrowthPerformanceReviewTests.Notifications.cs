using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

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

        var notifications = hr.GetRequiredService<IMyGrowthNotifications>();
        var notification = Assert.Single((await notifications.ListAsync(new(), Token)).Items);
        Assert.False(notification.IsRead);
        var key = notification.Key;
        Assert.Equal(GrowthNotificationKind.PreparationDue, key.Kind);
        Assert.Equal(targetOn, notification.DueOn);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            employee.GetRequiredService<IMyGrowthNotifications>().MarkReadAsync(key, Token)
        );

        var first = hr.GetRequiredService<IGrowthNotificationEmailDelivery>();
        var second = replica.GetRequiredService<IGrowthNotificationEmailDelivery>();
        var attempts = new List<GrowthNotificationEmail>();
        await first.DeliverAsync(
            _ => true,
            (email, _) =>
            {
                attempts.Add(email);
                return Task.FromResult(false);
            },
            Token
        );

        Task<bool> Accept(GrowthNotificationEmail email, CancellationToken cancellationToken)
        {
            lock (attempts)
                attempts.Add(email);

            return Task.FromResult(true);
        }

        await second.DeliverAsync(_ => true, Accept, Token);
        Assert.Single(attempts);
        await notifications.MarkReadAsync(key, Token);
        Assert.True(Assert.Single((await notifications.ListAsync(new(), Token)).Items).IsRead);
        Assert.Contains(
            (await hr.GetRequiredService<IMyGrowthInbox>().ListAsync(new(), Token)).Items,
            IsPreparationReminder
        );

        clock.Now = clock.Now.AddMinutes(1);
        await Task.WhenAll(
            first.DeliverAsync(_ => true, Accept, Token),
            second.DeliverAsync(_ => true, Accept, Token)
        );
        Assert.Equal(2, attempts.Count);
        Assert.Equal(attempts[0], attempts[1]);
        Assert.Equal(setup.Person.Slug, attempts[1].Notice.Preparation!.PersonSlug);
        await first.DeliverAsync(_ => true, Accept, Token);
        Assert.Equal(2, attempts.Count);

        await schedule.PrepareScheduledReviewAsync(setup.Person.Slug, Token);
        Assert.Empty((await notifications.ListAsync(new(), Token)).Items);
        await first.DeliverAsync(_ => true, Accept, Token);
        Assert.Equal(2, attempts.Count);
    }

    [Fact]
    public async Task Unit_ReviewEmailDelivery_UncoveredNoticeClaimsNoReceiptLease()
    {
        var setup = await SetupAsync();
        var clock = new ReviewScheduleClock(new(2030, 3, 3, 12, 0, 0, TimeSpan.Zero));
        var claims = new ReceiptLeaseClaims();
        await using var hr = fixture.Services(
            setup.Hr,
            setup.Organization,
            clock: clock,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(claims))
        );
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                setup.Hr,
                new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
                Token
            );
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        await schedule.SaveSettingsAsync(new(true, 12, 1, 0), Token);
        await schedule.SaveFirstTargetAsync(setup.Person.Slug, new(new(2030, 3, 1), 0), Token);

        var notice = Assert.Single(
            (await hr.GetRequiredService<IMyGrowthNotifications>().ListAsync(new(), Token)).Items
        );
        var activityAt = Assert.IsType<DateTimeOffset>(notice.ActivityAt);
        var before = new NotificationEmailTarget(
            "growth-fixture@example.test",
            activityAt.AddMinutes(1)
        );
        var covering = new NotificationEmailTarget("growth-fixture@example.test", activityAt);
        var sent = new List<GrowthNotificationKey>();
        Task<bool> Send(NotificationEmailTarget target, GrowthNotificationEmail email)
        {
            if (!target.Covers(email.Notice.ActivityAt))
                return Task.FromResult(false);

            sent.Add(email.Notice.Key);
            return Task.FromResult(true);
        }

        var delivery = hr.GetRequiredService<IGrowthNotificationEmailDelivery>();
        var setupLocks = claims.Locks;
        await delivery.DeliverAsync(before.Covers, (email, _) => Send(before, email), Token);
        Assert.Empty(sent);
        Assert.Equal(setupLocks, claims.Locks);

        await delivery.DeliverAsync(covering.Covers, (email, _) => Send(covering, email), Token);
        Assert.Equal(notice.Key, Assert.Single(sent));
        Assert.True(claims.Locks > setupLocks);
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
        var assigned = hr.GetRequiredService<IMyGrowthNotifications>();
        var personal = employee.GetRequiredService<IMyGrowthNotifications>();
        var initial = Assert.Single((await assigned.ListAsync(new(), Token)).Items);
        Assert.Equal(GrowthNotificationKind.ConsolidationAssigned, initial.Key.Kind);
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
        Assert.Equal(GrowthNotificationKind.ApprovalRequested, approval.Key.Kind);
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
        Assert.Equal(GrowthNotificationKind.ConsolidationAssigned, revision.Key.Kind);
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
        Assert.Equal(GrowthNotificationKind.ResultReleased, result.Key.Kind);
        Assert.Equal(review.Id, result.ReviewId);
        await personal.MarkReadAsync(result.Key, Token);
        Assert.True(Assert.Single((await personal.ListAsync(new(), Token)).Items).IsRead);
    }
}

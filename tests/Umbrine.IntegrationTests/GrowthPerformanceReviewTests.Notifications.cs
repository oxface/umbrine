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

        var notifications = hr.GetRequiredService<IMyReviewPreparationNotifications>();
        var notification = Assert.Single((await notifications.ListAsync(new(), Token)).Items);
        Assert.False(notification.IsRead);
        var key = new ReadReviewPreparationNotification(notification.PersonId, targetOn);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            employee
                .GetRequiredService<IMyReviewPreparationNotifications>()
                .MarkReadAsync(key, Token)
        );

        var first = hr.GetRequiredService<IReviewPreparationEmailDelivery>();
        var second = replica.GetRequiredService<IReviewPreparationEmailDelivery>();
        var attempts = new List<ReviewPreparationEmail>();
        await first.DeliverAsync(
            (email, _) =>
            {
                attempts.Add(email);
                return Task.FromResult(false);
            },
            Token
        );

        Task<bool> Accept(ReviewPreparationEmail email, CancellationToken cancellationToken)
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
        Assert.Equal(setup.Person.Slug, attempts[1].PersonSlug);
        await first.DeliverAsync(Accept, Token);
        Assert.Equal(2, attempts.Count);

        await schedule.PrepareScheduledReviewAsync(setup.Person.Slug, Token);
        Assert.Empty((await notifications.ListAsync(new(), Token)).Items);
        await first.DeliverAsync(Accept, Token);
        Assert.Equal(2, attempts.Count);
    }
}

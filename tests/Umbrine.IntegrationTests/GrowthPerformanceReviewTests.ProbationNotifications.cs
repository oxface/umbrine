using Microsoft.Extensions.DependencyInjection;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_ProbationEndReminder_UsesLocalPreparationDateAndReschedulesOnce()
    {
        var setup = await SetupAsync();
        var preset = await CreateProbationPresetAsync(setup);
        var clock = new ReviewScheduleClock(new(2026, 11, 15, 23, 59, 0, TimeSpan.Zero));
        await using var hr = fixture.Services(setup.Hr, setup.Organization, clock: clock);
        await using var employee = fixture.Services(
            setup.Employee,
            setup.Organization,
            clock: clock
        );
        var cases = hr.GetRequiredService<IProbations>();
        var probation = await cases.ApplyPresetAsync(
            new(setup.Person.Slug, preset.Id, preset.Version, new(2026, 9, 1), setup.First),
            Token
        );
        var notices = hr.GetRequiredService<IMyProbationNotifications>();
        var employeeNotices = employee.GetRequiredService<IMyProbationNotifications>();
        Assert.Empty(await notices.ListCurrentAsync(Token));

        clock.Now = clock.Now.AddMinutes(1);
        var reminder = Assert.Single(await notices.ListCurrentAsync(Token));
        Assert.Equal(ProbationNotificationKind.EndApproaching, reminder.Key.Kind);
        Assert.Equal(probation.Case.EndOn, reminder.EndOn);
        Assert.Empty(await employeeNotices.ListCurrentAsync(Token));
        await notices.MarkReadAsync(reminder.Key, Token);

        var delivery = hr.GetRequiredService<IProbationNotificationEmailDelivery>();
        var sent = new Dictionary<string, ProbationNotificationKey>();
        Task<bool> Send(
            string messageId,
            ProbationNotification notice,
            CancellationToken cancellationToken
        )
        {
            sent.Add(messageId, notice.Key);
            return Task.FromResult(true);
        }

        await delivery.DeliverAsync(_ => true, Send, Token);
        await delivery.DeliverAsync(_ => true, Send, Token);
        Assert.Equal(reminder.Key, Assert.Single(sent).Value);
        Assert.True(Assert.Single(await notices.ListCurrentAsync(Token)).IsRead);

        var extended = await cases.ExtendAsync(
            probation.Case.Id,
            new(new(2026, 12, 31), "Extend the plan", probation.Version),
            Token
        );
        Assert.Empty(await notices.ListCurrentAsync(Token));
        await Assert.ThrowsAsync<ProbationNotFoundException>(() =>
            notices.MarkReadAsync(reminder.Key, Token)
        );

        clock.Now = new(2026, 12, 17, 0, 0, 0, TimeSpan.Zero);
        var replacement = Assert.Single(await notices.ListCurrentAsync(Token));
        Assert.Equal(extended.Case.EndOn, replacement.EndOn);
        Assert.NotEqual(reminder.Key, replacement.Key);
        Assert.False(replacement.IsRead);
        await delivery.DeliverAsync(_ => true, Send, Token);
        Assert.Equal(2, sent.Count);

        await cases.CancelAsync(
            probation.Case.Id,
            new("Case no longer needed", extended.Version),
            Token
        );
        Assert.Empty(await notices.ListCurrentAsync(Token));
        Assert.Contains(await employeeNotices.ListCurrentAsync(Token), x =>
            x.Key.Kind == ProbationNotificationKind.Cancelled
        );
    }
}

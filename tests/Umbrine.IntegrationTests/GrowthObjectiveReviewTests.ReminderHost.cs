using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    private const string FirstAddress = "first-address@example.test";
    private const string FreshAddress = "fresh-address@example.test";

    [Fact]
    public async Task Unit_ReviewReminderHost_StableTargetMailsTheNoticeToItsAddress()
    {
        var run = await ScanReminderHostAsync(_ => Target(FirstAddress));

        Assert.True(run.Recipients.SequenceEqual([FirstAddress]), run.Describe());
    }

    [Fact]
    public async Task Unit_ReviewReminderHost_TargetRevokedBeforeSendMailsNothing()
    {
        var run = await ScanReminderHostAsync(lookup => lookup == 1 ? Target(FirstAddress) : null);

        Assert.True(
            run.Lookups >= 2,
            "The host must read the email target again. " + run.Describe()
        );
        Assert.True(run.Recipients.Count == 0, run.Describe());
    }

    [Fact]
    public async Task Unit_ReviewReminderHost_AddressChangedBeforeSendMailsTheFreshAddress()
    {
        var run = await ScanReminderHostAsync(lookup =>
            Target(lookup == 1 ? FirstAddress : FreshAddress)
        );

        Assert.True(run.Recipients.SequenceEqual([FreshAddress]), run.Describe());
    }

    private static NotificationEmailTarget Target(string address) =>
        new(address, DateTimeOffset.UnixEpoch);

    /// <summary>
    /// Starts the real review-reminder scan against one pending objective notice. The scripted
    /// audience answers each of the recipient's email-target lookups, and a recording SMTP server
    /// observes what the host sends.
    /// </summary>
    private async Task<ReminderRun> ScanReminderHostAsync(
        Func<int, NotificationEmailTarget?> target
    )
    {
        var setup = await SetupAsync();
        await using (var owner = fixture.Services(setup.Owner, setup.Organization.Id))
            await owner
                .GetRequiredService<IMyObjectiveReviews>()
                .RequestAgreementAsync(
                    setup.Objective.Slug,
                    new(0, setup.Objective.Version),
                    Token
                );

        // The scan only lists recipients with a verified address; the scripted audience then
        // decides which target the host sees.
        await using (var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id))
            await reviewer
                .GetRequiredService<INotificationAudience>()
                .RecordVerifiedEmailAsync(setup.Reviewer, "listed@example.test", Token);

        await using var smtp = new RecordingSmtpServer();
        var lookups = new ShiftingNotificationAudience.Counter();
        using var logs = new CapturedLogs();
        await using var host = fixture.Application.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Email:SmtpHost", "127.0.0.1");
            builder.UseSetting("Email:SmtpPort", smtp.Port.ToString(CultureInfo.InvariantCulture));
            builder.UseSetting("Email:RequireStartTls", "false");
            builder.UseSetting("ReviewReminderEmail:Enabled", "true");
            builder.UseSetting("ReviewReminderEmail:ScanInterval", "00:00:01");
            builder.UseSetting("ReviewReminderEmail:GrowthOrigin", "https://portal.test");
            builder.UseSetting("ReviewReminderEmail:EmployeeOrigin", "https://portal.test");
            builder.UseSetting("ReviewReminderEmail:PersonnelOrigin", "https://portal.test");
            builder.UseSetting("ReviewReminderEmail:ProjectsOrigin", "https://portal.test");
            builder.UseSetting("ReviewReminderEmail:OrganizationOrigin", "https://portal.test");
            builder.UseSetting("ReviewReminderEmail:HiringOrigin", "https://portal.test");
            builder.ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.AddProvider(logs));
                var registered = services.Single(service =>
                    service.ServiceType == typeof(INotificationAudience)
                );
                services.Remove(registered);
                services.AddScoped<INotificationAudience>(
                    provider => new ShiftingNotificationAudience(
                        (INotificationAudience)
                            ActivatorUtilities.CreateInstance(
                                provider,
                                registered.ImplementationType!
                            ),
                        setup.Organization.Id,
                        setup.Reviewer,
                        target,
                        lookups
                    )
                );
            });
        });
        _ = host.Services;

        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline && smtp.Recipients.Count == 0 && lookups.Value < 2)
            await Task.Delay(TimeSpan.FromMilliseconds(200), Token);

        // Let later scans run so a send that only fails closed is not mistaken for a pending one.
        await Task.Delay(TimeSpan.FromSeconds(3), Token);
        return new(smtp.Recipients, lookups.Value, logs.Text);
    }

    private sealed record ReminderRun(IReadOnlyList<string> Recipients, int Lookups, string Logs)
    {
        internal string Describe() =>
            $"Recipients [{string.Join(", ", Recipients)}], lookups {Lookups}. {Logs}";
    }
}

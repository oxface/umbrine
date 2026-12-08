using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task TimeReportingDeadlineReminder_RuleOrAccountLinkRecordedAfterReminderTime_IsDatedWhenRecorded()
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var colleagueSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var colleague = await fixture.Account(colleagueSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Deadline reminder timing", Token);
        string colleagueEmail;
        await using (var admission = fixture.Services(owner.Id, organization.Id))
            colleagueEmail = await AdmitReviewerAsync(admission, colleague.Id);

        var cutoff = new DateTimeOffset(2026, 9, 30, 12, 0, 0, TimeSpan.Zero);
        var clock = new ReportingTestClock(cutoff.AddDays(-2));
        await using var admin = fixture.Services(owner.Id, organization.Id, clock: clock);
        await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Employee");
        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock))
        );
        using var employee = await ClientAsync(application, ownerSubject, null);
        using var colleagueClient = await ClientAsync(
            application,
            colleagueSubject,
            colleagueEmail
        );
        await ReadAsync<BusinessPermissionGrant>(
            await employee.PutAsJsonAsync(
                $"/api/organizations/{organization.Slug}/business-grants/{owner.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.ManageSettings, true, 0),
                Token
            )
        );
        var settingsPath = $"/api/organizations/{organization.Slug}/time-reporting/settings";
        var weekly = new WeeklyReportingDeadline(DayOfWeek.Wednesday, new(12, 0));
        var saved = await ReadAsync<TimeReportingSettings>(
            await employee.PutAsJsonAsync(
                settingsPath,
                new SaveTimeReportingSettings(
                    40,
                    [],
                    [],
                    0,
                    new(weekly, null, ReminderLeadHours: 1)
                ),
                Token
            )
        );

        // The rule and account link predate the reminder time, which keeps dating the reminder.
        clock.Now = cutoff.AddMinutes(-30);
        var due = await DeadlineReminderAsync(employee, organization.Slug, cutoff);
        Assert.Equal(cutoff.AddHours(-1), due.ActivityAt);

        clock.Now = cutoff.AddMinutes(-20);
        await LinkPersonAsync(admin, owner.Id, colleague.Id, "Casey Colleague");
        clock.Now = cutoff.AddMinutes(-15);
        var linked = await DeadlineReminderAsync(colleagueClient, organization.Slug, cutoff);
        Assert.Equal(cutoff.AddMinutes(-20), linked.ActivityAt);

        clock.Now = cutoff.AddMinutes(-10);
        await ReadAsync<TimeReportingSettings>(
            await employee.PutAsJsonAsync(
                settingsPath,
                new SaveTimeReportingSettings(
                    40,
                    [],
                    [],
                    saved.Version,
                    new(weekly, null, ReminderLeadHours: 2)
                ),
                Token
            )
        );
        clock.Now = cutoff.AddMinutes(-5);
        var revised = await DeadlineReminderAsync(employee, organization.Slug, cutoff);
        Assert.Equal(cutoff.AddMinutes(-10), revised.ActivityAt);
    }

    private static async Task<HttpClient> ClientAsync(
        WebApplicationFactory<Program> application,
        string subject,
        string? email
    )
    {
        var client = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        client.DefaultRequestHeaders.Add("Test-Subject", subject);
        if (email is not null)
        {
            client.DefaultRequestHeaders.Add("Test-Email", email);
            client.DefaultRequestHeaders.Add("Test-Email-Verified", "True");
        }

        await SetCsrfAsync(client);
        return client;
    }

    private static async Task<WorkflowNotice> DeadlineReminderAsync(
        HttpClient client,
        string organizationSlug,
        DateTimeOffset dueAt
    )
    {
        var reminder = Assert.Single(
            await ReportingNoticesAsync(client, organizationSlug),
            notice => notice.DueAt == dueAt
        );
        Assert.Equal("time.weekly-deadline", reminder.Key.Kind);
        return reminder;
    }
}

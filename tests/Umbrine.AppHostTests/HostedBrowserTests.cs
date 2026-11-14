using Aspire.Hosting.Testing;

namespace Umbrine.AppHostTests;

public sealed class HostedBrowserTests(ITestOutputHelper output)
{
    [Fact(Explicit = true)]
    public async Task E2EAppHost_PlaywrightJourneys_Pass()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        timeout.CancelAfter(TimeSpan.FromMinutes(20));
        var token = timeout.Token;

        output.WriteLine("Starting the isolated E2E AppHost.");
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_E2E_AppHost>(
                ["--environment=Development"],
                token
            );
        await using var app = await builder.BuildAsync(token);
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(token);
        startup.CancelAfter(TimeSpan.FromMinutes(3));
        await app.StartAsync(startup.Token);
        output.WriteLine("E2E AppHost started; waiting for portals and worker health.");
        await Task.WhenAll(
            app.ResourceNotifications.WaitForResourceHealthyAsync(
                "organization-portal",
                startup.Token
            ),
            app.ResourceNotifications.WaitForResourceHealthyAsync(
                "personnel-portal",
                startup.Token
            ),
            app.ResourceNotifications.WaitForResourceHealthyAsync("hiring-portal", startup.Token),
            app.ResourceNotifications.WaitForResourceHealthyAsync("growth-portal", startup.Token),
            app.ResourceNotifications.WaitForResourceHealthyAsync("help-portal", startup.Token),
            app.ResourceNotifications.WaitForResourceHealthyAsync("operator-portal", startup.Token),
            app.ResourceNotifications.WaitForResourceHealthyAsync("worker", startup.Token)
        );

        output.WriteLine("Portals and worker are healthy; starting Playwright journeys.");
        await FiniteResource.RunAsync(app, "playwright", output, token);
        output.WriteLine("Playwright journeys completed successfully.");
    }
}

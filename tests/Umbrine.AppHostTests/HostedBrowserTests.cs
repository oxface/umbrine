using System.Text.Json;
using Aspire.Hosting;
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
        timeout.CancelAfter(TimeSpan.FromMinutes(35));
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

        if (
            Environment.GetEnvironmentVariable("UmbrineBrowserRunner__EndpointFile") is
            { } endpointFile
        )
        {
            output.WriteLine(
                "Portals and worker are healthy; handing endpoints to the external runner."
            );
            await PublishEndpointsAsync(app, endpointFile, token);
            return;
        }

        output.WriteLine("Portals and worker are healthy; starting Playwright journeys.");
        await FiniteResource.RunAsync(app, "playwright", output, token);
        output.WriteLine("Playwright journeys completed successfully.");
    }

    private static async Task PublishEndpointsAsync(
        DistributedApplication app,
        string endpointFile,
        CancellationToken cancellationToken
    )
    {
        var resources = new Dictionary<string, string>
        {
            ["IDENTITY"] = "identity",
            ["ORGANIZATION"] = "organization-portal",
            ["PERSONNEL"] = "personnel-portal",
            ["MAIL"] = "mail",
            ["HIRING"] = "hiring-portal",
            ["OPERATOR"] = "operator-portal",
            ["GROWTH"] = "growth-portal",
            ["HELP"] = "help-portal",
        };
        var origins = resources.ToDictionary(
            pair => $"UMBRINE_E2E_{pair.Key}_ORIGIN",
            pair => app.GetEndpoint(pair.Value, "http").GetLeftPart(UriPartial.Authority)
        );
        var temporary = endpointFile + ".tmp";
        await File.WriteAllTextAsync(
            temporary,
            JsonSerializer.Serialize(origins),
            cancellationToken
        );
        File.Move(temporary, endpointFile);

        var stopFile = Path.Combine(Path.GetDirectoryName(endpointFile)!, "stop");
        while (!File.Exists(stopFile))
            await Task.Delay(100, cancellationToken);
    }
}

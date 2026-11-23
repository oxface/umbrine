using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;
using Aspire.Hosting.Testing;
using Umbrine.Testing;

namespace Umbrine.BrowserTests;

public sealed class HostedBrowserTests(ITestOutputHelper output)
{
    private static readonly string[] Portals =
    [
        "organization",
        "personnel",
        "hiring",
        "growth",
        "employee",
        "projects",
        "help",
        "operator",
    ];

    [Fact(Explicit = true)]
    public async Task E2EAppHost_PlaywrightJourneys_Pass()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        timeout.CancelAfter(TimeSpan.FromMinutes(35));
        var token = timeout.Token;

        var servedPortals =
            Environment
                .GetEnvironmentVariable("Playwright__Portals")
                ?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.Ordinal)
                .ToArray()
            ?? Portals;
        Assert.NotEmpty(servedPortals);
        Assert.All(servedPortals, portal => Assert.Contains(portal, Portals));

        output.WriteLine(
            $"Starting the isolated E2E AppHost for {string.Join(", ", servedPortals)}."
        );
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_E2E_AppHost>(
                ["--environment=Development"],
                token
            );
        var repository = Path.GetFullPath("../..", builder.AppHostDirectory);
        foreach (var portal in Portals.Except(servedPortals))
            builder.CreateResourceBuilder<ViteAppResource>(portal + "-portal").WithExplicitStart();

        await using var app = await builder.BuildAsync(token);
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(token);
        startup.CancelAfter(TimeSpan.FromMinutes(3));
        await app.StartAsync(startup.Token);
        await Task.WhenAll(
            servedPortals
                .Select(portal => portal + "-portal")
                .Append("worker")
                .Select(resource =>
                    app.ResourceNotifications.WaitForResourceHealthyAsync(resource, startup.Token)
                )
        );

        using var run = new HostedTestRun(repository, "browser");
        output.WriteLine(
            $"Selected portals and worker are healthy. Browser reports: {run.Reports}"
        );
        await RunPlaywrightAsync(app, repository, servedPortals, run, token);
    }

    private static async Task RunPlaywrightAsync(
        DistributedApplication app,
        string repository,
        string[] servedPortals,
        HostedTestRun run,
        CancellationToken cancellationToken
    )
    {
        var start = NativeTestProcess.Command(
            "node",
            repository,
            Path.Combine(repository, "node_modules", "@playwright", "test", "cli.js"),
            "test"
        );
        foreach (var portal in Portals)
            SetOrigin(portal, portal + "-portal");

        SetOrigin("identity", "identity");
        SetOrigin("mail", "mail");
        start.Environment["UMBRINE_E2E_PORTALS"] = string.Join(',', servedPortals);
        start.Environment["UMBRINE_E2E_PRIVATE_DIR"] = run.PrivateDirectory;
        start.Environment["UMBRINE_E2E_REPORT_DIR"] = run.Reports;
        start.Environment["UMBRINE_E2E_CI_PLAN"] = Environment.GetEnvironmentVariable(
            "Playwright__PlanId"
        );
        foreach (
            var (setting, option) in new[]
            {
                ("Grep", "--grep"),
                ("Project", "--project"),
                ("RepeatEach", "--repeat-each"),
                ("TestList", "--test-list"),
                ("Shard", "--shard"),
                ("Test", ""),
            }
        )
        {
            if (
                Environment.GetEnvironmentVariable($"Playwright__{setting}")
                is not { Length: > 0 } value
            )
                continue;

            if (option.Length > 0)
                start.ArgumentList.Add(option);

            start.ArgumentList.Add(value);
        }

        var code = await NativeTestProcess.RunAsync(
            start,
            cancellationToken,
            Path.Combine(run.Reports, "playwright.log")
        );
        Assert.True(code == 0, $"Playwright exited with code {code}. Reports: {run.Reports}");
        var reportPath = Path.Combine(run.Reports, "test-results", "results.json");
        await using var report = File.OpenRead(reportPath);
        using var results = await JsonDocument.ParseAsync(
            report,
            cancellationToken: cancellationToken
        );
        Assert.True(
            results.RootElement.GetProperty("stats").GetProperty("expected").GetInt32() > 0,
            $"Playwright did not run any passing journeys. Check the selectors and {reportPath}."
        );

        void SetOrigin(string name, string resource)
        {
            start.Environment[$"UMBRINE_E2E_{name.ToUpperInvariant()}_ORIGIN"] = app.GetEndpoint(
                    resource,
                    "http"
                )
                .GetLeftPart(UriPartial.Authority);
        }
    }
}

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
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
        // Stop child processes before the run's 35 minutes end so the AppHost can be disposed.
        var workRemaining = TimeSpan.FromMinutes(35) - TimeSpan.FromSeconds(45);
        var stopWork = DateTimeOffset.UtcNow + workRemaining;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        timeout.CancelAfter(workRemaining);
        var token = timeout.Token;

        var servedPortals = Environment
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
        using var run = new HostedTestRun(repository, "browser");
        var results = Directory.CreateDirectory(Path.Combine(run.Reports, "test-results"));
        foreach (var result in new[] { "results.json", "portal-setup.json", "environment.json" })
            File.Delete(Path.Combine(results.FullName, result));

        File.Delete(Path.Combine(run.Reports, "browser-startup.json"));
        BrowserPortals.Configure(builder, Portals, servedPortals, run);

        await using var app = await builder.BuildAsync(token);
        var stage = "AppHost startup";
        var startupElapsed = Stopwatch.StartNew();
        try
        {
            using var startup = CancellationTokenSource.CreateLinkedTokenSource(token);
            startup.CancelAfter(TimeSpan.FromMinutes(3));
            await app.StartAsync(startup.Token);
            startup.CancelAfter(Timeout.InfiniteTimeSpan);

            stage = "portal asset builds";
            await BrowserPortals.BuildAsync(
                app,
                repository,
                Portals,
                servedPortals,
                run,
                output,
                token
            );

            stage = "portal and worker readiness";
            startup.CancelAfter(TimeSpan.FromMinutes(3));
            await Task.WhenAll(
                BrowserPortals.StartAsync(app, servedPortals, startup.Token),
                app.ResourceNotifications.WaitForResourceHealthyAsync(
                    "worker",
                    WaitBehavior.StopOnResourceUnavailable,
                    startup.Token
                )
            );
        }
        catch (Exception exception)
        {
            var diagnostic = new
            {
                stage,
                elapsedMs = startupElapsed.ElapsedMilliseconds,
                failure = exception.GetType().Name,
                resources = builder.Resources.Select(resource =>
                {
                    app.ResourceNotifications.TryGetCurrentState(resource.Name, out var state);
                    return new
                    {
                        resource.Name,
                        state = state?.Snapshot.State?.Text,
                        exitCode = state?.Snapshot.ExitCode,
                        checks = state?.Snapshot.HealthReports.Select(check => new
                        {
                            check.Name,
                            status = check.Status?.ToString(),
                        }),
                    };
                }),
            };
            var path = Path.Combine(run.Reports, "browser-startup.json");
            File.WriteAllText(path, JsonSerializer.Serialize(diagnostic));
            throw new InvalidOperationException(
                $"Browser setup failed during {stage}. See {path}.",
                exception
            );
        }

        output.WriteLine(
            $"Selected portals and worker are healthy. Browser reports: {run.Reports}"
        );
        await RunPlaywrightAsync(app, repository, servedPortals, run, stopWork, token);
    }

    private static async Task RunPlaywrightAsync(
        DistributedApplication app,
        string repository,
        string[] servedPortals,
        HostedTestRun run,
        DateTimeOffset stopWork,
        CancellationToken cancellationToken
    )
    {
        // Give Playwright time to finalize its native reports before killing the process tree.
        var suiteMilliseconds = (long)
            Math.Min(
                TimeSpan.FromMinutes(30).TotalMilliseconds,
                (stopWork.AddSeconds(-15) - DateTimeOffset.UtcNow).TotalMilliseconds
            );
        Assert.True(suiteMilliseconds > 0, "No time remains for Playwright.");
        var start = NativeTestProcess.Command(
            "node",
            repository,
            Path.Combine(repository, "node_modules", "@playwright", "test", "cli.js"),
            "test",
            "--global-timeout",
            suiteMilliseconds.ToString(CultureInfo.InvariantCulture)
        );
        foreach (var portal in Portals)
            SetOrigin(portal, portal + "-portal");

        SetOrigin("identity", "identity");
        SetOrigin("mail", "mail");
        start.Environment["UMBRINE_E2E_PORTALS"] = string.Join(',', servedPortals);
        start.Environment["UMBRINE_E2E_PRIVATE_DIR"] = run.PrivateDirectory;
        start.Environment["UMBRINE_E2E_REPORT_DIR"] = run.Reports;
        foreach (
            var (setting, option) in new[]
            {
                ("Grep", "--grep"),
                ("Project", "--project"),
                ("RepeatEach", "--repeat-each"),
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

        // Playwright also exits with 0 when a journey is skipped or is expected to fail.
        var unproven = Journeys(results.RootElement)
            .Where(journey => !journey.Passed)
            .Select(journey => journey.Title)
            .ToArray();
        Assert.True(
            unproven.Length == 0,
            $"Journeys must pass, not be skipped or expected to fail: {string.Join("; ", unproven)}"
        );

        void SetOrigin(string name, string resource)
        {
            start.Environment[$"UMBRINE_E2E_{name.ToUpperInvariant()}_ORIGIN"] =
                BrowserPortals.Origin(app, resource);
        }
    }

    private static IEnumerable<(string Title, bool Passed)> Journeys(JsonElement suite)
    {
        if (suite.TryGetProperty("specs", out var specs))
            foreach (var spec in specs.EnumerateArray())
            {
                var title = $"{spec.GetProperty("file")}: {spec.GetProperty("title")}";
                foreach (var test in spec.GetProperty("tests").EnumerateArray())
                    yield return (
                        title,
                        test.GetProperty("status").ValueEquals("expected")
                            && test.GetProperty("expectedStatus").ValueEquals("passed")
                    );
            }

        if (suite.TryGetProperty("suites", out var suites))
            foreach (var journey in suites.EnumerateArray().SelectMany(Journeys))
                yield return journey;
    }
}

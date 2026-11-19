using System.Reflection;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Umbrine.Testing;

namespace Umbrine.HostedEvalTests;

public sealed class HostedEvaluationTests(ITestOutputHelper output)
{
    [Fact(Explicit = true)]
    public async Task EvalsAppHost_SelectedProfile_MatchesExpectedOutcomes()
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var profile = EvaluationProfiles.Create(
            Environment.GetEnvironmentVariable("UMBRINE_EVAL_PROFILE") ?? "offline",
            configuration
        );
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        timeout.CancelAfter(profile.Timeout);
        var token = timeout.Token;

        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_Evals_AppHost>(
                profile.Arguments,
                token
            );
        // Native test hosting isolates configuration. Opt in to the eval AppHost's credential store,
        // then allow CI environment parameters to override it. No other AppHost's secrets are loaded.
        var savedParameters = new ConfigurationBuilder()
            .AddUserSecrets("umbrine-evals-apphost", reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build()
            .GetSection("Parameters")
            .AsEnumerable()
            .Where(setting => setting.Value is not null);
        builder.Configuration.AddInMemoryCollection(savedParameters);
        var providerSettings = builder
            .Resources.OfType<IResourceWithEnvironment>()
            .SingleOrDefault(resource => resource.Name == "evaluation-settings");
        await using var app = await builder.BuildAsync(token);
        await app.StartAsync(token);

        var repository = Path.GetFullPath("../..", builder.AppHostDirectory);
        using var run = new HostedTestRun(repository, "evaluation");
        var buildConfiguration = typeof(HostedEvaluationTests)
            .Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!
            .Configuration;
        var start = NativeTestProcess.Command(
            "dotnet",
            repository,
            "run",
            "--project",
            "tests/Umbrine.InferenceEvals",
            "--configuration",
            buildConfiguration,
            "--no-build",
            "--no-launch-profile"
        );
        start.Environment.Remove("UMBRINE_EVAL_PROFILE");
        foreach (var (key, value) in profile.Settings)
            start.Environment[$"Evaluation__{key}"] = value;

        if (providerSettings is not null)
        {
            var settings = await ExecutionConfigurationBuilder
                .Create(providerSettings)
                .WithEnvironmentVariablesConfig()
                .BuildAsync(
                    app.Services.GetRequiredService<DistributedApplicationExecutionContext>(),
                    NullLogger.Instance,
                    token
                );
            if (settings.Exception is not null)
                throw new InvalidOperationException(
                    "The requested evaluation parameters could not be resolved."
                );

            foreach (var (key, value) in settings.EnvironmentVariables)
                start.Environment[key] = value;
        }

        start.Environment["Evaluation__OutputDirectory"] = run.Reports;
        var code = await NativeTestProcess.RunAsync(
            start,
            token,
            Path.Combine(run.Reports, "evaluation.log")
        );
        output.WriteLine($"Native evaluation reports: {run.Reports}");
        Assert.True(code == 0, $"Evaluation exited with code {code}.");
    }
}

using Aspire.Hosting.Testing;
using Microsoft.Extensions.Configuration;

namespace Umbrine.AppHostTests;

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
        await using var app = await builder.BuildAsync(token);
        await app.StartAsync(token);
        await FiniteResource.RunAsync(app, "inference-evals", output, token);
    }
}

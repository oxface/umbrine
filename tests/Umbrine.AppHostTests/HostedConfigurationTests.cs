using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.Configuration;

namespace Umbrine.AppHostTests;

public sealed class HostedConfigurationTests
{
    [Theory(Explicit = true)]
    [InlineData("OpenAI")]
    [InlineData("Foundry")]
    public async Task EvalsAppHost_SelectedProviderParameters_ResolveWithoutInference(
        string provider
    )
    {
        var token = TestContext.Current.CancellationToken;
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_Evals_AppHost>(
                [
                    "--environment=Development",
                    "--Evaluation:Live=true",
                    "--Evaluation:Judge=true",
                    "--Evaluation:Models=gpt-6.1-terra,gpt-6.1-sol",
                    $"--Inference:Provider={provider}",
                ],
                token
            );
        var savedParameters = new ConfigurationBuilder()
            .AddUserSecrets("umbrine-evals-apphost", reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build()
            .GetSection("Parameters")
            .AsEnumerable()
            .Where(setting => setting.Value is not null);
        builder.Configuration.AddInMemoryCollection(savedParameters);
        var names =
            provider == "OpenAI"
                ? new[] { "openai-api-key" }
                : new[]
                {
                    "foundry-api-key",
                    "foundry-terra-deployment",
                    "foundry-sol-deployment",
                    "foundry-resource",
                };
        var parameters = builder
            .Resources.OfType<ParameterResource>()
            .Where(parameter => names.Contains(parameter.Name, StringComparer.Ordinal))
            .ToDictionary(parameter => parameter.Name, StringComparer.Ordinal);
        Assert.Equal(names.Length, parameters.Count);
        foreach (var parameter in parameters.Values)
            Assert.False(
                string.IsNullOrWhiteSpace(await parameter.GetValueAsync(token)),
                $"Supply Aspire parameter '{parameter.Name}' through the eval AppHost's user secrets or CI configuration."
            );

        // The app and evaluator resource are never started; no provider requests can occur.
    }
}

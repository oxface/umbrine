using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Umbrine.AppHostTests;

public sealed class HostedConfigurationTests
{
    [Fact(Explicit = true)]
    public async Task EvalsAppHost_SavedFoundryParameters_ResolveWithoutInference()
    {
        var token = TestContext.Current.CancellationToken;
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_Evals_AppHost>(
                [
                    "--environment=Development",
                    "--Evaluation:Live=true",
                    "--Evaluation:Judge=true",
                    "--Evaluation:Models=gpt-6.1-terra,gpt-6.1-sol",
                ],
                token
            );
        var parameters = builder
            .Resources.OfType<ParameterResource>()
            .Where(parameter => parameter.Name.StartsWith("foundry-", StringComparison.Ordinal))
            .ToDictionary(parameter => parameter.Name, StringComparer.Ordinal);
        foreach (
            var name in new[]
            {
                "foundry-api-key",
                "foundry-terra-deployment",
                "foundry-sol-deployment",
            }
        )
            Assert.True(parameters.ContainsKey(name), $"Expected Aspire parameter '{name}'.");

        foreach (var parameter in parameters.Values)
            Assert.False(
                string.IsNullOrWhiteSpace(await parameter.GetValueAsync(token)),
                $"Supply Aspire parameter '{parameter.Name}' through the eval AppHost's user secrets or CI configuration."
            );

        // The app and evaluator resource are never started; no provider requests can occur.
    }
}

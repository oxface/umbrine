using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;

namespace Umbrine.Orchestration;

internal static class FoundryDevelopment
{
    public static void ConfigureClient<TResource>(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<TResource> resource,
        string models = "gpt-6.1-terra,gpt-6.1-sol"
    )
        where TResource : IResourceWithEnvironment
    {
        var key = builder
            .AddParameter("foundry-api-key", secret: true)
            .WithDescription("API key for the existing Azure Foundry resource.");
        resource
            .WithEnvironment("Inference__Foundry__ApiKey", key)
            .WithEnvironment("OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT", "false");

        foreach (var setting in new[] { "ResourceEndpoint", "OpenAIEndpoint" })
        {
            if (builder.Configuration[$"Inference:Foundry:{setting}"] is { Length: > 0 } endpoint)
                resource.WithEnvironment($"Inference__Foundry__{setting}", endpoint);
        }

        if (
            string.IsNullOrWhiteSpace(builder.Configuration["Inference:Foundry:ResourceEndpoint"])
            || string.IsNullOrWhiteSpace(builder.Configuration["Inference:Foundry:OpenAIEndpoint"])
        )
        {
            var name = builder
                .AddParameter("foundry-resource")
                .WithDescription("Azure Foundry resource name, without a URL or project path.");
            resource.WithEnvironment("Inference__Foundry__ResourceName", name);
        }

        foreach (
            var model in models
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.Ordinal)
        )
        {
            var (parameter, setting) = model switch
            {
                "gpt-6.1-terra" => ("foundry-terra-deployment", "TerraDeployment"),
                "gpt-6.1-sol" => ("foundry-sol-deployment", "SolDeployment"),
                _ => throw new ArgumentException("Select gpt-6.1-terra or gpt-6.1-sol."),
            };
            var deployment = builder
                .AddParameter(parameter)
                .WithDescription($"Actual deployment name for {model} in your Foundry resource.");
            resource.WithEnvironment($"Inference__Foundry__{setting}", deployment);
        }
    }
}

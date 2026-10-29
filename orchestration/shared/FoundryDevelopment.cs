using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;

namespace Umbrine.Orchestration;

public static class FoundryDevelopment
{
    public static void ConfigureLocal(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server
    )
    {
        if (builder.Configuration.GetValue<bool>("Foundry:Enabled"))
            ConfigureClient(builder, server);
    }

    public static void ConfigureClient(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> resource,
        string models = "gpt-6.1-terra,gpt-6.1-sol"
    )
    {
        var key = builder
            .AddParameter("foundry-api-key", secret: true)
            .WithDescription("API key for the existing Azure Foundry resource.");
        resource
            .WithEnvironment("Foundry__ApiKey", key)
            .WithEnvironment("OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT", "false");

        foreach (var setting in new[] { "ResourceEndpoint", "OpenAIEndpoint" })
        {
            if (builder.Configuration[$"Foundry:{setting}"] is { Length: > 0 } endpoint)
                resource.WithEnvironment($"Foundry__{setting}", endpoint);
        }

        if (
            string.IsNullOrWhiteSpace(builder.Configuration["Foundry:ResourceEndpoint"])
            || string.IsNullOrWhiteSpace(builder.Configuration["Foundry:OpenAIEndpoint"])
        )
        {
            var name = builder
                .AddParameter("foundry-resource")
                .WithDescription("Azure Foundry resource name, without a URL or project path.");
            resource.WithEnvironment("Foundry__ResourceName", name);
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
            resource.WithEnvironment($"Foundry__{setting}", deployment);
        }
    }
}

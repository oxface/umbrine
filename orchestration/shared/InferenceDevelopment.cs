using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;

namespace Umbrine.Orchestration;

public static class InferenceDevelopment
{
    public static void ConfigureLocal(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server
    )
    {
        if (builder.Configuration.GetValue("Inference:Enabled", true))
            ConfigureClient(builder, server);
    }

    public static void ConfigureClient<TResource>(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<TResource> resource,
        string models = "gpt-6.1-terra,gpt-6.1-sol"
    )
        where TResource : IResourceWithEnvironment
    {
        var provider = builder.Configuration["Inference:Provider"] ?? "OpenAI";
        resource.WithEnvironment("Inference__Provider", provider);
        if (provider == "Foundry")
        {
            FoundryDevelopment.ConfigureClient(builder, resource, models);
            return;
        }

        if (provider != "OpenAI")
            throw new ArgumentException("Select OpenAI or Foundry for Inference:Provider.");

        var key = builder
            .AddParameter("openai-api-key", secret: true)
            .WithDescription("OpenAI API key. Save to user secrets; never commit this value.");
        resource
            .WithEnvironment("Inference__OpenAI__ApiKey", key)
            .WithEnvironment("OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT", "false");
        foreach (var setting in new[] { "TerraModel", "SolModel" })
        {
            if (builder.Configuration[$"Inference:OpenAI:{setting}"] is { Length: > 0 } model)
                resource.WithEnvironment($"Inference__OpenAI__{setting}", model);
        }
    }
}

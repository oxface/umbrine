using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;
using Umbrine.Orchestration;

var builder = DistributedApplication.CreateBuilder(args);
builder.Configuration["ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE"] ??= "27000-27999";

if (builder.Configuration.GetValue("Evaluation:Live", false))
{
    var settings = builder.AddResource(new EvaluationSettings()).ExcludeFromManifest();
    var configuredModels = builder.Configuration["Evaluation:Models"];
    var models = string.IsNullOrWhiteSpace(configuredModels) ? "gpt-6.1-terra" : configuredModels;
    if (builder.Configuration.GetValue<bool>("Evaluation:Calibration"))
        models = "";
    if (builder.Configuration.GetValue<bool>("Evaluation:Judge"))
        models += "," + (builder.Configuration["Evaluation:JudgeModel"] ?? "gpt-6.1-sol");

    InferenceDevelopment.ConfigureClient(builder, settings, models);
}

await builder.Build().RunAsync();

internal sealed class EvaluationSettings()
    : Resource("evaluation-settings"),
        IResourceWithEnvironment;

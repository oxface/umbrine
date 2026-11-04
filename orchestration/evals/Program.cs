using Microsoft.Extensions.Configuration;
using Umbrine.Orchestration;

var builder = DistributedApplication.CreateBuilder(args);
builder.Configuration["ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE"] ??= "27000-27999";

var live = builder.Configuration.GetValue("Evaluation:Live", true);
var evaluator = builder
    .AddProject<Projects.Umbrine_InferenceEvals>("inference-evals", launchProfileName: null)
    .WithEnvironment("Evaluation__Live", live ? "true" : "false")
    .WithEnvironment(
        "Evaluation__OutputDirectory",
        Path.GetFullPath("../../.artifacts/evals", builder.AppHostDirectory)
    )
    .WithExplicitStart()
    .ExcludeFromManifest();

foreach (
    var setting in new[]
    {
        "Agent",
        "Models",
        "Judge",
        "JudgeModel",
        "JudgeReasoningEffort",
        "JudgeMaxOutputTokens",
        "Calibration",
        "CalibrationSplit",
        "Case",
        "Repetitions",
        "MaxCalls",
        "MaxOutputTokens",
        "ReasoningEffort",
        "TimeoutSeconds",
    }
)
{
    if (builder.Configuration[$"Evaluation:{setting}"] is { Length: > 0 } value)
        evaluator.WithEnvironment($"Evaluation__{setting}", value);
}

if (live)
{
    var configuredModels = builder.Configuration["Evaluation:Models"];
    var models = string.IsNullOrWhiteSpace(configuredModels) ? "gpt-6.1-terra" : configuredModels;
    if (builder.Configuration.GetValue<bool>("Evaluation:Calibration"))
        models = "";
    if (builder.Configuration.GetValue<bool>("Evaluation:Judge"))
        models += "," + (builder.Configuration["Evaluation:JudgeModel"] ?? "gpt-6.1-sol");

    InferenceDevelopment.ConfigureClient(builder, evaluator, models);
}

await builder.Build().RunAsync();

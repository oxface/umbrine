using Microsoft.Extensions.Configuration;

namespace Umbrine.InferenceEvals;

internal static class DirectEvaluationConfiguration
{
    internal static void Apply(ConfigurationManager configuration)
    {
        if (Environment.GetEnvironmentVariable("UMBRINE_EVAL_PROFILE") is { Length: > 0 } name)
        {
            var profile = Testing.EvaluationProfiles.Create(name, configuration);
            configuration.AddInMemoryCollection(
                profile.Settings.Select(item =>
                    KeyValuePair.Create<string, string?>($"Evaluation:{item.Key}", item.Value)
                )
            );
        }

        if (
            string.IsNullOrWhiteSpace(configuration["Evaluation:OutputDirectory"])
            && Environment.GetEnvironmentVariable("UMBRINE_TEST_RUN_ID") is { } runId
        )
        {
            if (
                runId.Length is 0 or > 100
                || !runId.All(value => char.IsAsciiLetterOrDigit(value) || value == '-')
            )
                throw new ArgumentException(
                    "UMBRINE_TEST_RUN_ID must use only letters, digits and hyphens."
                );

            configuration["Evaluation:OutputDirectory"] = Path.Combine(
                ".artifacts",
                "test-runs",
                runId,
                "evaluation"
            );
        }

        if (
            !configuration.GetValue<bool>("Evaluation:Live")
            && !configuration.GetValue<bool>("Evaluation:Judge")
        )
            return;

        var saved = new ConfigurationBuilder()
            .AddUserSecrets("umbrine-evals-apphost", reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build();
        foreach (var entry in saved.GetSection("Inference").AsEnumerable())
            if (entry.Value is not null && string.IsNullOrWhiteSpace(configuration[entry.Key]))
                configuration[entry.Key] = entry.Value;

        foreach (
            var (parameter, setting) in new[]
            {
                ("openai-api-key", "OpenAI:ApiKey"),
                ("foundry-api-key", "Foundry:ApiKey"),
                ("foundry-resource", "Foundry:ResourceName"),
                ("foundry-terra-deployment", "Foundry:TerraDeployment"),
                ("foundry-sol-deployment", "Foundry:SolDeployment"),
            }
        )
        {
            var key = $"Inference:{setting}";
            if (
                string.IsNullOrWhiteSpace(configuration[key])
                && saved[$"Parameters:{parameter}"] is { } value
            )
                configuration[key] = value;
        }

        // The standalone evaluator retains the provider configuration's private telemetry policy.
        Environment.SetEnvironmentVariable(
            "OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT",
            "false"
        );
    }
}

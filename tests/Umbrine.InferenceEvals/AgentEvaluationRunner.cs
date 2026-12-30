using Gloaming.Evaluations;
using Microsoft.Extensions.Configuration;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals;

public static partial class EvaluationRunner
{
    public static async Task<int> RunSuiteAsync(
        AgentEvaluationSuite suite,
        IConfiguration configuration,
        EvaluationOptions settings,
        CancellationToken cancellationToken
    )
    {
        settings.Validate();
        var caseIds = Split(settings.Case);
        var tags = Split(settings.Tags);
        if (settings.CalibrationSplit != "all")
            tags = [.. tags, settings.CalibrationSplit];

        // Cost admission is application policy. Pass the same selection to Gloaming, which
        // validates IDs and owns the actual case/target/repetition matrix.
        var cases = suite
            .Scenarios.Where(item =>
                (caseIds.Length == 0 || caseIds.Contains(item.Id, StringComparer.Ordinal))
                && tags.All(tag =>
                    item.Split == tag || item.Tags?.Contains(tag, StringComparer.Ordinal) == true
                )
            )
            .ToArray();
        if (cases.Length == 0)
            throw new ArgumentException("No matching evaluation scenarios.");

        var models = settings.Calibration
            ? ["fixed-proposal"]
            : (
                string.IsNullOrWhiteSpace(settings.Models) ? suite.DefaultModel : settings.Models
            ).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (models.Length == 0)
            throw new ArgumentException("Select at least one model.");
        var operations = checked(cases.Length * models.Length * settings.Repetitions);
        var expectedCalls = settings.Live
            ? checked(
                operations
                * (
                    (settings.Calibration ? 0 : suite.MaxGenerationCalls)
                    + (settings.Judge ? suite.JudgeCallsPerScenario : 0)
                )
            )
            : 0;
        if (operations > 100 || expectedCalls > settings.MaxCalls)
            throw new ArgumentException(
                "The selected matrix exceeds Evaluation:MaxCalls, including judges."
            );

        var provider = configuration.GetSection("Inference").Get<InferenceClientOptions>() ?? new();
        foreach (
            var model in (settings.Calibration ? [] : models).Concat(
                settings.Judge ? [settings.JudgeModel] : []
            )
        )
        {
            if (model is not ("gpt-6.1-terra" or "gpt-6.1-sol"))
                throw new ArgumentException("Unknown evaluation model.");
            if (settings.Live)
                _ = provider.Model(model);
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var composition = new AgentEvaluationComposition(suite, settings, provider, stop);
        Console.WriteLine(
            $"{(settings.Calibration ? "LIVE JUDGE CALIBRATION" : settings.Live ? "LIVE" : "OFFLINE FIXTURES")}: {operations} operations; up to {expectedCalls} provider calls including judges; retries=0."
        );
        var report = await Gloaming.Evaluations.EvaluationRunner.RunAsync(
            composition.Suite(suite.Scenarios.ToArray()),
            models.Select(composition.Target).ToArray(),
            new EvaluationRunOptions
            {
                CaseIds = caseIds,
                Tags = tags,
                BaselineTargetId = string.IsNullOrWhiteSpace(settings.BaselineModel)
                    ? null
                    : settings.BaselineModel,
                Repetitions = settings.Repetitions,
                MaxOperations = 100,
                MaxConcurrency = 1,
                MaxModelCalls = settings.Live ? settings.MaxCalls : 0,
                IncludeJudges = settings.Judge,
                AttemptTimeout = TimeSpan.FromSeconds(settings.TimeoutSeconds),
            },
            cancellationToken: stop.Token
        );
        // Gloaming awaits cooperative cleanup and returns cancellation/failure evidence.
        // Persist it without the cancelled run token, then return a failing process status.
        await EvaluationReports.WriteAsync(report, suite, cases, settings);
        return report.Passed ? 0 : 1;
    }

    private static string[] Split(string selection) =>
        selection.Split(
            ',',
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
        );
}

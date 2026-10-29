using Microsoft.Extensions.AI.Evaluation;

namespace Umbrine.InferenceEvals;

public static class CalibrationExpectations
{
    public static bool MatchesExpectedFailures(
        EvaluationResult result,
        IEnumerable<string> expectedMetrics,
        IEnumerable<string> deterministicMetrics,
        IReadOnlyList<string> expectedFailures
    ) =>
        expectedFailures.Count > 0
        && expectedMetrics.Any()
        && expectedFailures.All(name => expectedMetrics.Contains(name, StringComparer.Ordinal))
        && expectedMetrics.All(name =>
            result.Metrics.TryGetValue(name, out var metric)
            && metric.Interpretation
                is {
                    Rating: not (EvaluationRating.Unknown or EvaluationRating.Inconclusive)
                } interpretation
            && interpretation.Failed == expectedFailures.Contains(name, StringComparer.Ordinal)
            && metric.Diagnostics?.All(diagnostic =>
                diagnostic.Severity != EvaluationDiagnosticSeverity.Error
            ) != false
            && metric is not BooleanMetric { Value: null }
            && (
                metric is not NumericMetric numeric
                || numeric.Value is { } number && double.IsFinite(number)
            )
            && Enum.IsDefined(interpretation.Rating)
            && (
                metric is not BooleanMetric { Value: { } value }
                || value != expectedFailures.Contains(name, StringComparer.Ordinal)
            )
        )
        && (
            !deterministicMetrics.Any()
            || Gloaming.Evaluations.EvaluationGate.Passed(result, deterministicMetrics)
        );
}

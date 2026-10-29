using Microsoft.Extensions.AI.Evaluation;

namespace Umbrine.InferenceEvals;

public static class EvaluationGate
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
            && metric is not NumericMetric { Value: null }
            && (
                metric is not BooleanMetric { Value: { } value }
                || value != expectedFailures.Contains(name, StringComparer.Ordinal)
            )
        )
        && Passed(result, deterministicMetrics);

    public static bool Passed(EvaluationResult result, IEnumerable<string> expectedMetrics) =>
        expectedMetrics.Any()
        && expectedMetrics.All(name =>
            result.Metrics.TryGetValue(name, out var metric)
            && metric.Interpretation
                is {
                    Failed: false,
                    Rating: not (EvaluationRating.Unknown or EvaluationRating.Inconclusive)
                }
            && metric.Diagnostics?.All(diagnostic =>
                diagnostic.Severity != EvaluationDiagnosticSeverity.Error
            ) != false
            && metric is not BooleanMetric { Value: not true }
            && metric is not NumericMetric { Value: null }
        );
}

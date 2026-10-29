using Microsoft.Extensions.AI.Evaluation.Reporting;
using Microsoft.Extensions.AI.Evaluation.Reporting.Formats.Html;
using Microsoft.Extensions.AI.Evaluation.Reporting.Formats.Json;

namespace Umbrine.InferenceEvals;

internal static class EvaluationReports
{
    public static async Task WriteAsync(
        ReportingConfiguration? reporting,
        string execution,
        string output,
        CallBudget budget
    )
    {
        if (reporting is null)
            return;

        var rows = new List<ScenarioRunResult>();
        await foreach (
            var row in reporting.ResultStore.ReadResultsAsync(
                executionName: execution,
                cancellationToken: CancellationToken.None
            )
        )
            rows.Add(row);

        var directory = Path.Combine(output, execution);
        Directory.CreateDirectory(directory);
        await new HtmlReportWriter(Path.Combine(directory, "report.html")).WriteReportAsync(
            rows,
            CancellationToken.None
        );
        await new JsonReportWriter(Path.Combine(directory, "report.json")).WriteReportAsync(
            rows,
            CancellationToken.None
        );
        Console.WriteLine(
            $"Native reports: {directory}. Provider calls: {budget.Calls}. Fixture success is not model quality evidence."
        );
    }
}

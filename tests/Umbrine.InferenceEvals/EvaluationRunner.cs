using Microsoft.Extensions.Configuration;
using Umbrine.InferenceEvals.Hiring.Criteria;

namespace Umbrine.InferenceEvals;

public static partial class EvaluationRunner
{
    public static async Task<int> RunAsync(
        IConfiguration configuration,
        CancellationToken cancellationToken
    )
    {
        var settings = configuration.GetSection("Evaluation").Get<EvaluationOptions>() ?? new();
        settings.Validate();

        var suite = settings.Agent switch
        {
            "personnel-checklist-drafting" => Personnel.ChecklistDraftEvaluationSuite.Load(
                settings.Calibration
            ),
            "growth-planning" => Growth.PlanningEvaluationSuite.Load(settings.Calibration),
            "growth-performance-review" => Growth.PerformanceReviewEvaluationSuite.Load(
                settings.Calibration
            ),
            "growth-objective-assistance" => Growth.ObjectiveAssistanceEvaluationSuite.Load(
                settings.Calibration
            ),
            "hiring-interview-report" => Hiring.Reports.InterviewReportEvaluationSuite.Load(
                settings.Calibration
            ),
            "hiring-interview-preparation" => Hiring.Preparation.PreparationEvaluationSuite.Load(
                settings.Calibration
            ),
            "text-formatting" => TextFormatting.TextFormattingEvaluationSuite.Load(
                settings.Calibration
            ),
            "hiring-candidate-brief" => Hiring.Briefs.CandidateBriefEvaluationSuite.Load(
                settings.Calibration
            ),
            "hiring-opening-blueprint" => Hiring.Blueprints.OpeningBlueprintEvaluationSuite.Load(
                settings.Calibration
            ),
            "hiring-interview-content-batch" =>
                Hiring.InterviewContentBatches.InterviewContentBatchEvaluationSuite.Load(
                    settings.Calibration
                ),
            "hiring-interview-content" =>
                Hiring.InterviewContent.InterviewContentEvaluationSuite.Load(settings.Calibration),
            "hiring-criterion" => await CriterionEvaluationSuite.LoadAsync(
                settings.Calibration,
                cancellationToken
            ),
            "hiring-opening" => Hiring.Openings.OpeningEvaluationSuite.Load(settings.Calibration),
            "hiring-opening-type" => Hiring.OpeningTypes.OpeningTypeEvaluationSuite.Load(
                settings.Calibration
            ),
            _ => throw new ArgumentException("Unknown evaluation agent."),
        };
        return await RunSuiteAsync(suite, configuration, settings, cancellationToken);
    }
}

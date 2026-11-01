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

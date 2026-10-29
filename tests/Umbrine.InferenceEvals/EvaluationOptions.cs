namespace Umbrine.InferenceEvals;

public sealed class EvaluationOptions
{
    public string Agent { get; set; } = "hiring-criterion";
    public bool Live { get; set; }
    public bool Judge { get; set; }
    public bool Calibration { get; set; }
    public string CalibrationSplit { get; set; } = "all";
    public string JudgeModel { get; set; } = "gpt-6.1-sol";

    // Empty selects the agent's configured model; a matrix is an explicit development comparison.
    public string Models { get; set; } = "";
    public string Case { get; set; } = "";
    public string Tags { get; set; } = "";
    public string BaselineModel { get; set; } = "";
    public int Repetitions { get; set; } = 1;
    public int MaxCalls { get; set; } = 12;
    public int? MaxOutputTokens { get; set; }
    public string? ReasoningEffort { get; set; }
    public int JudgeMaxOutputTokens { get; set; } = 4096;
    public string JudgeReasoningEffort { get; set; } = "low";
    public int TimeoutSeconds { get; set; } = 900;
    public string OutputDirectory { get; set; } = ".artifacts/evals";

    internal void Validate()
    {
        if (Calibration && !string.IsNullOrWhiteSpace(Models))
            throw new ArgumentException(
                "Calibration scores fixed proposals; select JudgeModel and omit Models."
            );

        if (
            Repetitions is < 1 or > 3
            || MaxCalls is < 1 or > 100
            || MaxOutputTokens is < 256 or > 16384
            || JudgeMaxOutputTokens is < 256 or > 16384
            || TimeoutSeconds < 1
            || ReasoningEffort is not (null or "low" or "medium" or "high")
            || JudgeReasoningEffort is not ("low" or "medium" or "high")
            || (Judge && !Live)
            || (Calibration && (!Live || !Judge))
            || CalibrationSplit is not ("all" or "development" or "validation")
            || (!Calibration && CalibrationSplit != "all")
        )
            throw new ArgumentException(
                "Invalid evaluation settings; judges require explicit live mode."
            );
    }
}

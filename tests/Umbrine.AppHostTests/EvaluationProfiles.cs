using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace Umbrine.AppHostTests;

internal sealed record EvaluationProfile(IReadOnlyDictionary<string, string> Settings)
{
    public string[] Arguments =>
        [
            "--environment=Development",
            .. Settings.Select(item => $"--Evaluation:{item.Key}={item.Value}"),
        ];

    public TimeSpan Timeout =>
        TimeSpan.FromSeconds(
            Math.Min(
                2_000_000,
                (long)int.Parse(Settings["MaxCalls"], CultureInfo.InvariantCulture)
                    * int.Parse(Settings["TimeoutSeconds"], CultureInfo.InvariantCulture)
                    + 120
            )
        );
}

internal static class EvaluationProfiles
{
    private static readonly HashSet<string> OverrideKeys =
    [
        "Agent",
        "Case",
        "Tags",
        "BaselineModel",
        "Models",
        "Repetitions",
        "MaxCalls",
        "MaxOutputTokens",
        "ReasoningEffort",
        "JudgeModel",
        "JudgeMaxOutputTokens",
        "JudgeReasoningEffort",
        "TimeoutSeconds",
    ];

    public static EvaluationProfile Create(string name, IConfiguration overrides)
    {
        var settings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Agent"] = "hiring-criterion",
            ["Models"] = "",
            ["Case"] = "",
            ["Live"] = "true",
            ["Judge"] = "true",
            ["JudgeModel"] = "gpt-6.1-sol",
            ["JudgeReasoningEffort"] = "low",
            ["JudgeMaxOutputTokens"] = "4096",
            ["Calibration"] = "false",
            ["CalibrationSplit"] = "all",
            ["Repetitions"] = "1",
            ["TimeoutSeconds"] = "900",
        };
        settings["MaxCalls"] = name switch
        {
            "offline" => "1",
            "generate" => "13",
            "smoke" => "4",
            "regression" => "52",
            "compare" => "104",
            "calibration" => "13",
            "calibration-development" => "6",
            "calibration-validation" => "7",
            _ => throw new ArgumentException(
                "Select a documented evaluation profile.",
                nameof(name)
            ),
        };
        if (name == "offline")
            settings["Live"] = "false";

        if (name is "offline" or "generate")
            settings["Judge"] = "false";

        if (name == "smoke")
            settings["Case"] = "sparse-notes";

        if (name == "compare")
        {
            settings["Models"] = "gpt-6.1-terra,gpt-6.1-sol";
            settings["BaselineModel"] = "gpt-6.1-terra";
        }

        if (name.StartsWith("calibration", StringComparison.Ordinal))
        {
            settings["Calibration"] = "true";
            settings["CalibrationSplit"] = name switch
            {
                "calibration-development" => "development",
                "calibration-validation" => "validation",
                _ => "all",
            };
        }

        foreach (var item in overrides.GetSection("Evaluation").GetChildren())
        {
            if (!OverrideKeys.Contains(item.Key) || item.Value is null)
                throw new ArgumentException(
                    "Only documented evaluation settings may override a profile."
                );

            settings[item.Key] = item.Value;
        }

        if (
            !int.TryParse(settings["MaxCalls"], CultureInfo.InvariantCulture, out var calls)
            || calls is < 1 or > 200
            || !int.TryParse(
                settings["TimeoutSeconds"],
                CultureInfo.InvariantCulture,
                out var timeout
            )
            || timeout < 1
        )
            throw new ArgumentException("Supply a call budget of 1–200 and a positive timeout.");

        return new EvaluationProfile(settings);
    }
}

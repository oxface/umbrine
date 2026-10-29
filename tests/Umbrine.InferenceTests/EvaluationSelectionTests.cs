using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Umbrine.Inference.Foundry;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.Hiring.Criteria;

namespace Umbrine.InferenceTests;

public sealed class EvaluationSelectionTests
{
    [Theory]
    [InlineData("refine-description,english-scale", "", "refine-description,english-scale")]
    [InlineData("", "source-notes", "source-duplicate-code-quality,source-combined-tools-process")]
    [InlineData(
        "",
        "refinement,partial-scope",
        "description-only-incomplete,rubric-only-incomplete"
    )]
    public async Task EvaluationRunner_CaseOrTagSelection_ReportsOnlySelectedScenarios(
        string cases,
        string tags,
        string expected
    )
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "umbrine-eval-selection-" + Guid.NewGuid()
        );
        try
        {
            var token = TestContext.Current.CancellationToken;
            var suite = await CriterionEvaluationSuite.LoadAsync(false, token);
            Assert.Equal(
                0,
                await EvaluationRunner.RunSuiteAsync(
                    suite,
                    new ConfigurationBuilder().Build(),
                    new()
                    {
                        Case = cases,
                        Tags = tags,
                        OutputDirectory = directory,
                    },
                    token
                )
            );
            using var ledger = JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    Directory.GetFiles(directory, "run.json", SearchOption.AllDirectories).Single(),
                    token
                )
            );
            Assert.Equal(
                expected.Split(',').Order(),
                ledger
                    .RootElement.GetProperty("attempts")
                    .EnumerateArray()
                    .Select(attempt => attempt.GetProperty("caseId").GetString())
                    .Order()
            );
            Assert.Equal(64, ledger.RootElement.GetProperty("datasetVersion").GetString()!.Length);
            Assert.Equal(0, ledger.RootElement.GetProperty("modelCalls").GetInt32());
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task EvaluationRunner_UnknownCaseAmongValidCases_RejectsBeforeWritingReports()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "umbrine-eval-selection-" + Guid.NewGuid()
        );
        var token = TestContext.Current.CancellationToken;
        var suite = await CriterionEvaluationSuite.LoadAsync(false, token);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            EvaluationRunner.RunSuiteAsync(
                suite,
                new ConfigurationBuilder().Build(),
                new() { Case = "sparse-notes,unknown-case", OutputDirectory = directory },
                token
            )
        );
        Assert.False(Directory.Exists(directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EvaluationComposition_JudgeMode_DeclaresNativeScoresOrCalibrationExpectation(
        bool calibration
    )
    {
        var source = await CriterionEvaluationSuite.LoadAsync(
            calibration,
            TestContext.Current.CancellationToken
        );
        using var stop = new CancellationTokenSource();
        var composition = new AgentEvaluationComposition(
            source,
            new()
            {
                Live = true,
                Judge = true,
                Calibration = calibration,
            },
            new FoundryOptions(),
            stop
        );
        var judge = Assert.Single(
            composition.Suite(source.Scenarios.ToArray()).Checks,
            check => check.IsJudge
        );
        Assert.Equal<string>(
            calibration ? ["JudgeExpectation"] : ["Relevance", "Coherence", "CriterionQuality"],
            judge.MetricNames
        );
    }
}

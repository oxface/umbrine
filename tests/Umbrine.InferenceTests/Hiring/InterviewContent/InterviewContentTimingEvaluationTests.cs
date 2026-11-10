using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.Hiring.InterviewContent;
using Umbrine.InferenceEvals.Hiring.InterviewContentBatches;

namespace Umbrine.InferenceTests.Hiring.InterviewContent;

public sealed class InterviewContentTimingEvaluationTests
{
    [Theory]
    [InlineData(2, 12, true)]
    [InlineData(12, 12, false)]
    [InlineData(null, 12, false)]
    [InlineData(2, null, false)]
    public async Task InterviewBatchTiming_ContrastingQuestionDepth_RejectsFlatOrMissingEstimates(
        int? brief,
        int? deep,
        bool expected
    )
    {
        var scenario = InterviewContentBatchEvaluationSuite
            .Load(false)
            .Scenarios.Single(x => x.Id == "timing-depth-contrast");
        var original = JsonSerializer.Deserialize<InterviewContentBatchProposal>(
            scenario.Item.Response!,
            JsonSerializerOptions.Web
        )!;
        var proposal = original with
        {
            Items = original
                .Items.Select(
                    (item, index) =>
                        item with
                        {
                            Text = item.Text with { EstimatedMinutes = index == 0 ? brief : deep },
                        }
                )
                .ToArray(),
        };
        var result = await EvaluateAsync(scenario, proposal);
        Assert.True(((BooleanMetric)result.Metrics["DomainValidity"]).Value);
        Assert.Equal(expected, ((BooleanMetric)result.Metrics["DurationEstimate"]).Value);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(12, false)]
    [InlineData(null, false)]
    public async Task InterviewQuestionTiming_BriefQuestion_RejectsBlanketTwelveMinutes(
        int? minutes,
        bool expected
    )
    {
        var scenario = InterviewContentEvaluationSuite
            .Load(false)
            .Scenarios.Single(x => x.Id == "timing-brief-question");
        var proposal = InterviewContentTimingExamples.Brief with
        {
            Text = InterviewContentTimingExamples.Brief.Text with { EstimatedMinutes = minutes },
        };
        var result = await EvaluateAsync(scenario, proposal);
        Assert.Equal(expected, ((BooleanMetric)result.Metrics["DurationEstimate"]).Value);
    }

    [Fact]
    public async Task InterviewQuestionTiming_ReestimateOnly_PreservesAllOtherText()
    {
        var scenario = InterviewContentEvaluationSuite
            .Load(false)
            .Scenarios.Single(x => x.Id == "timing-reestimate-only");
        var accepted = await EvaluateAsync(scenario, InterviewContentTimingExamples.Brief);
        Assert.True(((BooleanMetric)accepted.Metrics["HumanFieldPreservation"]).Value);
        var rewritten = await EvaluateAsync(
            scenario,
            InterviewContentTimingExamples.Brief with
            {
                Text = InterviewContentTimingExamples.Brief.Text with
                {
                    Concepts = "Changed while estimating",
                },
            }
        );
        Assert.False(((BooleanMetric)rewritten.Metrics["HumanFieldPreservation"]).Value);
    }

    [Fact]
    public async Task InterviewQuestionTiming_UnrelatedEdit_PreservesUnknownEstimate()
    {
        var scenario = InterviewContentEvaluationSuite
            .Load(false)
            .Scenarios.Single(x => x.Id == "preserve-manual-prompt");
        var proposal = JsonSerializer.Deserialize<InterviewContentProposal>(
            scenario.Item.Response!,
            JsonSerializerOptions.Web
        )!;
        Assert.Null(proposal.Text.EstimatedMinutes);
        Assert.True(
            (
                (BooleanMetric)(await EvaluateAsync(scenario, proposal)).Metrics["DurationEstimate"]
            ).Value
        );
        Assert.False(
            (
                (BooleanMetric)
                    (
                        await EvaluateAsync(
                            scenario,
                            proposal with
                            {
                                Text = proposal.Text with { EstimatedMinutes = 12 },
                            }
                        )
                    ).Metrics["DurationEstimate"]
            ).Value
        );
    }

    private static async Task<EvaluationResult> EvaluateAsync<T>(
        AgentEvaluationScenario scenario,
        T proposal
    )
    {
        var response = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(proposal, JsonSerializerOptions.Web)
            )
        );
        return await Assert
            .Single(scenario.CreateChecks())
            .EvaluateAsync(
                scenario.Item.Split().QueryMessages,
                response,
                cancellationToken: TestContext.Current.CancellationToken
            );
    }
}

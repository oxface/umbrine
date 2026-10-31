using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.Hiring.Criteria;

namespace Umbrine.InferenceTests.Hiring.Criteria;

public sealed class CriterionDraftAgentTests
{
    [Fact]
    public async Task CriterionDraftAgent_CustomGenerationOptions_PreservesOptionsAndReturnsTypedCriterion()
    {
        using var client = FixtureChatClient.From(CriterionExamples.Draft);
        var options = new ChatOptions
        {
            MaxOutputTokens = 8192,
            Reasoning = new() { Effort = ReasoningEffort.High },
            Temperature = 0.3f,
        };
        var agent = CriterionDraftAgent.Create(client, "custom-deployment", options);
        var response = await agent.RunAsync<CriterionDraft>(
            CriterionDraftAgent.CreateMessage(new("Assess HTTP APIs", null, "")),
            cancellationToken: TestContext.Current.CancellationToken
        );

        Assert.Equal(CriterionExamples.Draft.Name, response.Result.Name);
        CriterionDraftRules.Validate(response.Result);
        var request = Assert.Single(client.Options)!;
        Assert.Equal("custom-deployment", request.ModelId);
        Assert.Equal(8192, request.MaxOutputTokens);
        Assert.Equal(ReasoningEffort.High, request.Reasoning?.Effort);
        Assert.Equal(0.3f, request.Temperature);
        Assert.Contains("Draft one reusable Hiring", request.Instructions);
        Assert.Null(options.Instructions);
        Assert.Null(options.AdditionalProperties);
    }

    [Theory]
    [InlineData("not JSON")]
    [InlineData("{\"name\":null,\"description\":\"test\",\"levels\":[]}")]
    public void CriterionDraftAgent_InvalidProposal_RejectsOutput(string output) =>
        Assert.Equal(
            InferenceFailure.InvalidOutput,
            Assert
                .Throws<InferenceException>(() =>
                    CriterionDraftAgent.ReadProposal(
                        new AgentResponse(new ChatMessage(ChatRole.Assistant, output))
                    )
                )
                .Failure
        );

    [Fact]
    public void CriterionDraftAgent_SelectedAlternativeScale_DoesNotImposeTechnicalLevels()
    {
        var proposal = new CriterionDraft(
            "English",
            "Communicate in English.",
            [
                new("basic", "Basic", "Handles simple phrases."),
                new("advanced", "Advanced", "Communicates fluently."),
            ]
        );
        var scale = proposal
            .Levels.Select(level => new RatingScaleLevel(level.Key, level.Label))
            .ToArray();
        var response = new AgentResponse(
            new ChatMessage(
                ChatRole.Assistant,
                System.Text.Json.JsonSerializer.Serialize(
                    proposal,
                    System.Text.Json.JsonSerializerOptions.Web
                )
            )
        );
        Assert.Equal("English", CriterionDraftAgent.ReadProposal(response, scale).Name);
        Assert.Throws<InferenceException>(() => CriterionDraftAgent.ReadProposal(response));
    }

    [Fact]
    public void CriterionDraftAgent_InvalidInput_RejectsBeforeInference()
    {
        Assert.Throws<ArgumentException>(() =>
            CriterionDraftAgent.CreateMessage(new(new string('x', 600000), null, ""))
        );
        Assert.Throws<ArgumentException>(() =>
            CriterionDraftAgent.CreateMessage(new("", null, ""))
        );
    }

    [Fact]
    public void CriterionDraftAgent_AlteredLevelOrder_RejectsRubric()
    {
        var original = CriterionExamples.Draft;
        Assert.Throws<InferenceException>(() =>
            CriterionDraftRules.Validate(
                original with
                {
                    Levels = original.Levels.Reverse().ToArray(),
                }
            )
        );
        Assert.Throws<InferenceException>(() =>
            CriterionDraftRules.Validate(
                original with
                {
                    Levels = original.Levels.Take(4).ToArray(),
                }
            )
        );
    }

    [Theory]
    [InlineData(CriterionProposalScope.Description)]
    [InlineData(CriterionProposalScope.Rubric)]
    public async Task CriterionDraftAgent_PartialScope_AllowsUnfinishedUnrelatedFields(
        CriterionProposalScope scope
    )
    {
        var blank = CriterionExamples.Draft with
        {
            Name = "",
            Description = "",
            Levels = CriterionExamples
                .Draft.Levels.Select(x => x with { Description = "" })
                .ToArray(),
        };
        var proposal =
            scope == CriterionProposalScope.Description
                ? blank with
                {
                    Description = "Design HTTP APIs.",
                }
                : blank with
                {
                    Levels = CriterionExamples.Draft.Levels,
                };
        using var client = FixtureChatClient.From(proposal);
        var agent = CriterionDraftAgent.Create(client, "fixture");
        var response = await agent.RunAsync<CriterionDraft>(
            CriterionDraftAgent.CreateMessage(
                new(
                    "Assess HTTP API design.",
                    blank,
                    "Complete only the requested scope.",
                    Scope: scope
                )
            ),
            cancellationToken: TestContext.Current.CancellationToken
        );
        CriterionDraftRules.Validate(response.Result, scope: scope);
        Assert.Throws<InferenceException>(() => CriterionDraftRules.Validate(response.Result));
        Assert.Equal("", response.Result.Name);
        Assert.Contains($"\"scope\":\"{scope}\"", Assert.Single(client.Requests).Last().Text);
    }
}

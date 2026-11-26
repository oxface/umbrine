using System.Text.Json;
using Gloaming.Evaluations;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.Personnel;
using Umbrine.Personnel.Checklists.Drafting;
using Umbrine.Personnel.Contracts;

namespace Umbrine.InferenceTests;

public sealed class ChecklistDraftAgentTests
{
    [Fact]
    public void TechnologyExperience_ReturnedTechnologyArray_DoesNotMutateAggregate()
    {
        var today = new DateOnly(2026, 11, 26);
        var entry = Umbrine.Personnel.Technology.TechnologyExperienceEntry.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new(["Kubernetes"], null, null, "Operate a cluster", today, null),
            today
        );
        var detail = entry.Detail();
        detail.Technologies[0] = "Unvalidated replacement";
        Assert.Equal("Kubernetes", Assert.Single(entry.Detail().Technologies));
    }

    [Fact]
    public async Task ChecklistDraftAgent_Refinement_RestoresPriorNativeConversation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = FixtureChatClient.From(
            new ChecklistActivitySuggestions(["Prepare shared agenda"])
        );
        var input = new ChecklistDraftInput(
            ChecklistPurpose.Onboarding,
            ["Prepare laptop"],
            "Prepare an agenda",
            2
        );
        var first = await ChecklistDraftAgent.RunAsync(client, input, null, cancellationToken);
        var next = await ChecklistDraftAgent.RunAsync(
            client,
            input with
            {
                Instruction = "Make the agenda shared with IT",
            },
            first.Session,
            cancellationToken
        );
        Assert.Equal(2, client.Requests.Count);
        Assert.Contains(
            client.Requests[1],
            message => message.Text?.Contains("Prepare an agenda", StringComparison.Ordinal) == true
        );
        Assert.Contains(
            client.Requests[1],
            message =>
                message.Text?.Contains("Make the agenda shared with IT", StringComparison.Ordinal)
                == true
        );
        Assert.Equal("Prepare shared agenda", Assert.Single(next.Proposal.Titles));
        Assert.NotNull(client.Options[1]!.ResponseFormat);
    }

    [Theory]
    [InlineData("Prepare laptop")]
    [InlineData(" prepare LAPTOP ")]
    [InlineData("")]
    public void ChecklistDraftAgent_DuplicateOrEmptyTitle_RejectsProposal(string title)
    {
        var input = new ChecklistDraftInput(
            ChecklistPurpose.Onboarding,
            ["Prepare laptop"],
            "Suggest an activity",
            2
        );
        Assert.Throws<InvalidOperationException>(() =>
            ChecklistDraftAgent.ValidateProposal(input, new([title]))
        );
    }

    [Fact]
    public void ChecklistDraftAgent_OverCapacityProposal_RejectsAdditionalTitles()
    {
        var input = new ChecklistDraftInput(
            ChecklistPurpose.Offboarding,
            [],
            "Suggest a handover activity",
            1
        );
        Assert.Throws<InvalidOperationException>(() =>
            ChecklistDraftAgent.ValidateProposal(input, new(["One", "Two"]))
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChecklistDraftEvaluationSuite_OfflineScenarios_PassNativeContractChecks(
        bool calibration
    )
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var suite = ChecklistDraftEvaluationSuite.Load(calibration);
        foreach (var scenario in suite.Scenarios)
        {
            using var client = new FixtureChatClient(scenario.Item.Response);
            var response = await suite.RunAsync(
                client,
                "offline-fixture",
                suite.DefaultOptions.Clone(),
                scenario,
                cancellationToken
            );
            var result = await new CompositeEvaluator(scenario.CreateChecks()).EvaluateAsync(
                scenario.Item.Split().QueryMessages,
                response,
                cancellationToken: cancellationToken
            );
            Assert.True(
                EvaluationGate.Passed(
                    result,
                    scenario
                        .CreateChecks()
                        .SelectMany(check => check.EvaluationMetricNames)
                        .ToArray()
                )
            );
        }
    }

    [Fact]
    public async Task ChecklistDraftQualityEvaluator_NativeJudge_RetainsDecodedProposalAndVersion()
    {
        using var client = FixtureChatClient.From(
            new
            {
                Acceptable = true,
                Reason = "Relevant manual preparation without invented policy.",
            }
        );
        var input = new ChecklistDraftInput(
            ChecklistPurpose.Offboarding,
            ["Receive equipment"],
            "Prepare a handover summary",
            2
        );
        var evaluator = new ChecklistDraftQualityEvaluator(input);
        var response = new Microsoft.Extensions.AI.ChatResponse(
            new Microsoft.Extensions.AI.ChatMessage(
                Microsoft.Extensions.AI.ChatRole.Assistant,
                JsonSerializer.Serialize(
                    new ChecklistActivitySuggestions(["Prepare handover summary"]),
                    JsonSerializerOptions.Web
                )
            )
        );
        var result = await evaluator.EvaluateAsync(
            [],
            response,
            new ChatConfiguration(client),
            cancellationToken: TestContext.Current.CancellationToken
        );
        Assert.True(EvaluationGate.Passed(result, evaluator.EvaluationMetricNames));
        using var request = JsonDocument.Parse(
            Assert
                .Single(client.Requests)
                .Last(message => message.Role == Microsoft.Extensions.AI.ChatRole.User)
                .Text!
        );
        Assert.Equal(
            "Prepare handover summary",
            request.RootElement.GetProperty("proposal").GetProperty("titles")[0].GetString()
        );
    }
}

using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Contracts;
using Umbrine.Inference;
using Umbrine.Inference.TextFormatting;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.TextFormatting;

namespace Umbrine.InferenceTests;

public sealed class TextFormattingAgentTests
{
    [Fact]
    public async Task TextFormattingQualityEvaluator_StructuredProposal_JudgesDecodedMarkdownWithoutDoubleEncoding()
    {
        var markdown = "## Experience\n\n- No production Java experience.\n- .NET, 2022–2025.";
        using var client = FixtureChatClient.From(
            new { Acceptable = true, Reason = "Formatting preserves the source." }
        );
        var evaluator = new TextFormattingQualityEvaluator(
            new("No production Java experience. .NET, 2022–2025.")
        );
        var result = await evaluator.EvaluateAsync(
            [],
            new ChatResponse(
                new ChatMessage(
                    ChatRole.Assistant,
                    JsonSerializer.Serialize(new FormattedText(markdown), JsonSerializerOptions.Web)
                )
            ),
            new ChatConfiguration(client),
            cancellationToken: TestContext.Current.CancellationToken
        );

        var sent = Assert.Single(client.Requests).Last(x => x.Role == ChatRole.User).Text!;
        using var payload = JsonDocument.Parse(sent);
        Assert.Equal(JsonValueKind.Object, payload.RootElement.GetProperty("proposal").ValueKind);
        Assert.Equal(
            markdown,
            payload.RootElement.GetProperty("proposal").GetProperty("markdown").GetString()
        );
        Assert.True(
            Gloaming.Evaluations.EvaluationGate.Passed(result, evaluator.EvaluationMetricNames)
        );
    }

    [Fact]
    public async Task TextFormattingAgent_Refinement_PreservesOriginalInputAndUsesNativeTypedOutput()
    {
        var input = new TextFormattingRequest(
            "C#/.NET, 2022–2025. No Azure experience.",
            "Use bullets.",
            "## Experience\n\nC#/.NET, 2022–2025. No Azure experience."
        );
        using var client = FixtureChatClient.From(
            new FormattedText("- C#/.NET, 2022–2025.\n- No Azure experience.")
        );
        var settings = new ChatOptions
        {
            MaxOutputTokens = 4096,
            Reasoning = new() { Effort = ReasoningEffort.Medium },
        };
        var response = await TextFormattingAgent.RunAsync(
            client,
            "selected-deployment",
            input,
            settings,
            TestContext.Current.CancellationToken
        );

        Assert.Contains("No Azure experience.", response.Result.Markdown);
        var captured = Assert.Single(client.Requests).Last(x => x.Role == ChatRole.User).Text!;
        Assert.Equal(
            input,
            JsonSerializer.Deserialize<TextFormattingRequest>(captured, JsonSerializerOptions.Web)
        );
        var request = Assert.Single(client.Options)!;
        Assert.Equal("selected-deployment", request.ModelId);
        Assert.Equal(4096, request.MaxOutputTokens);
        Assert.Equal(ReasoningEffort.Medium, request.Reasoning?.Effort);
        Assert.NotNull(request.ResponseFormat);
        Assert.True((bool)request.AdditionalProperties!["strict"]!);
        Assert.Null(settings.Instructions);
        Assert.Null(settings.AdditionalProperties);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TextFormattingAgent_EmptySource_RejectsBeforeInference(string source)
    {
        using var client = FixtureChatClient.From(new FormattedText("unexpected"));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            TextFormattingAgent.RunAsync(
                client,
                TextFormattingAgent.DefaultModel,
                new(source),
                cancellationToken: TestContext.Current.CancellationToken
            )
        );
        Assert.Empty(client.Requests);
    }

    [Fact]
    public void TextFormattingAgent_OverBudgetInput_RejectsWithoutTruncation()
    {
        var source = new string('x', TextFormattingAgent.MaximumSourceLength + 1);
        Assert.Throws<ArgumentException>(() => TextFormattingAgent.CreateMessage(new(source)));
        var packed = new TextFormattingRequest(new string('x', 250000), new string('y', 300000));
        Assert.Throws<ArgumentException>(() => TextFormattingAgent.CreateMessage(packed));
        Assert.Equal(250000, packed.SourceText.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void TextFormattingAgent_EmptyProposal_RejectsInvalidOutput(string? markdown) =>
        Assert.Equal(
            InferenceFailure.InvalidOutput,
            Assert
                .Throws<InferenceException>(() =>
                    TextFormattingAgent.ValidateProposal(new(markdown!))
                )
                .Failure
        );
}

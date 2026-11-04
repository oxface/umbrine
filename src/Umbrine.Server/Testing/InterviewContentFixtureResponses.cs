using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Server.Testing;

// Deterministic disposable-host fixture; never selected by the production provider.
public static class InterviewContentFixtureResponses
{
    public static bool IsContent(IEnumerable<ChatMessage> messages)
    {
        var text = messages.Last(message => message.Role == ChatRole.User).Text;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.TryGetProperty("kind", out _)
            && json.RootElement.TryGetProperty("criteria", out _);
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var text = messages.Last(message => message.Role == ChatRole.User).Text;
        using var document = JsonDocument.Parse(text);
        if (document.RootElement.TryGetProperty("count", out _))
            return RespondBatch(
                JsonSerializer.Deserialize<InterviewContentBatchInput>(
                    text,
                    JsonSerializerOptions.Web
                )!
            );
        var input = JsonSerializer.Deserialize<InterviewContentDraftInput>(
            messages.Last(message => message.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        var name = input.Criteria[0].Content.Name;
        var proposal = input.CurrentDraft.Text with
        {
            EstimatedMinutes = input.CurrentDraft.Text.EstimatedMinutes ?? 5,
            Name = string.IsNullOrWhiteSpace(input.CurrentDraft.Text.Name)
                ? name + " interview prompt"
                : input.CurrentDraft.Text.Name,
            Prompt =
                input.Kind == InterviewContentKind.PracticalExercise
                    ? "Implement a small example demonstrating "
                        + name
                        + ". Explain and test your design."
                    : "Describe a concrete example of "
                        + name
                        + ". Explain your approach and trade-offs.",
            Concepts = "Discuss practical evidence against the selected rubric.",
            PositiveSignals = "Clear reasoning, concrete examples, awareness of alternatives.",
            RedFlags = "Unsupported claims or inability to explain the example.",
            FollowUps = input.Feedback.Contains("failure", StringComparison.OrdinalIgnoreCase)
                ? "How would you test failure paths?"
                : "Which alternatives did you consider?",
        };
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(
                    new InterviewContentProposal(
                        proposal,
                        input
                            .Criteria.Select(source => new InterviewCriterionReference(
                                source.CriterionSlug,
                                source.Revision,
                                source
                                    .Content.Levels.Select(level => new InterviewLevelGuidance(
                                        level.Key,
                                        level.Description,
                                        "Explain a concrete example at " + level.Label + " depth."
                                    ))
                                    .ToArray()
                            ))
                            .ToArray()
                    ),
                    JsonSerializerOptions.Web
                )
            )
        )
        {
            ModelId = "e2e-fixture",
            FinishReason = ChatFinishReason.Stop,
        };
    }

    private static ChatResponse RespondBatch(InterviewContentBatchInput input)
    {
        var topics = new[]
        {
            "concurrent retries",
            "authorization boundaries",
            "pagination",
            "failure recovery",
            "caching",
            "validation",
            "versioning",
            "observability",
            "rate limiting",
            "compatibility",
        };
        var offset = input.Library.Existing.Count + input.Library.Excluded.Count;
        var items = Enumerable
            .Range(0, input.Count)
            .Select(index => new InterviewContentProposal(
                new(
                    input.Criteria[0].Content.Name
                        + ": "
                        + topics[(index + offset) % topics.Length],
                    "Discuss "
                        + topics[(index + offset) % topics.Length]
                        + " for "
                        + input.Criteria[0].Content.Name
                        + ". Give an example and explain trade-offs."
                        + (offset >= topics.Length ? " Variant " + offset : ""),
                    "Practical reasoning",
                    "Concrete evidence and alternatives",
                    "Unexplained assumptions",
                    input.Feedback.Contains("failure", StringComparison.OrdinalIgnoreCase)
                        ? "How would you test failure paths?"
                        : "What alternatives fit?"
                )
                {
                    EstimatedMinutes = 5 + index,
                    TechnologyContext = input.TechnologyContext,
                },
                input
                    .Criteria.Select(source => new InterviewCriterionReference(
                        source.CriterionSlug,
                        source.Revision,
                        source
                            .Content.Levels.Select(level => new InterviewLevelGuidance(
                                level.Key,
                                level.Description,
                                "Probe " + level.Label + " evidence."
                            ))
                            .ToArray()
                    ))
                    .ToArray()
            ))
            .ToArray();
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(
                    new InterviewContentBatchProposal(items),
                    JsonSerializerOptions.Web
                )
            )
        )
        {
            ModelId = "e2e-fixture",
            FinishReason = ChatFinishReason.Stop,
        };
    }
}

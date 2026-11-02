using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Server.Testing;

// Only deterministic E2E/integration transport; the real graph, persistence and adoption still execute.
public static class OpeningFixtureResponses
{
    public static bool IsOpening(IEnumerable<ChatMessage> messages) =>
        messages
            .Last(x => x.Role == ChatRole.User)
            .Text.Contains("\"source\":", StringComparison.Ordinal);

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var input = JsonSerializer.Deserialize<OpeningDraftInput>(
            messages.Last(x => x.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        if (input.Feedback.Contains("infer scope", StringComparison.OrdinalIgnoreCase))
            return OpeningScopeFixtureResponses.Respond(messages);
        var proposal = new OpeningProposal(
            input.CurrentDraft.Name.Length > 0 ? input.CurrentDraft.Name : "Backend engineer",
            "Opening-specific engineering requirements.",
            input
                .Source.Criteria.Where(x => x.IsInherited)
                .Select(source =>
                {
                    var previous =
                        input.CurrentDraft.Requirements.SingleOrDefault(x =>
                            x.CriterionSlug == source.CriterionSlug
                        ) ?? new(source.CriterionSlug, null, null, "", false);
                    previous = previous with { RevisionOverride = null };
                    if (
                        input.Feedback.Contains(
                            "description only",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                        return previous;
                    return previous with
                    {
                        TargetLevelKey =
                            input.Feedback.Contains("Strong", StringComparison.OrdinalIgnoreCase)
                            && source.Content.Levels.Any(x => x.Key == "strong")
                                ? "strong"
                                : previous.TargetLevelKey,
                        Priority = input.Feedback.Contains(
                            "High",
                            StringComparison.OrdinalIgnoreCase
                        )
                            ? OpeningPriority.High
                            : previous.Priority,
                        IsExcluded =
                            input.Feedback.Contains(
                                "exclude cloud",
                                StringComparison.OrdinalIgnoreCase
                            )
                                && source.IsInherited
                                && source.Content.Name.Contains(
                                    "Cloud",
                                    StringComparison.OrdinalIgnoreCase
                                )
                            || previous.IsExcluded,
                    };
                })
                .ToArray()
        );
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(
                    AuthoringFixturePlans.Opening(proposal),
                    JsonSerializerOptions.Web
                )
            )
        )
        {
            FinishReason = ChatFinishReason.Stop,
        };
    }
}

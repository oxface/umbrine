using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Blueprints;

namespace Umbrine.Server.Testing;

/// <summary>Disposable-host transport fixture; native workflows, persistence and authorization still execute.</summary>
public static class OpeningBlueprintFixtureResponses
{
    public static bool IsBlueprint(IEnumerable<ChatMessage> messages)
    {
        using var json = JsonDocument.Parse(messages.Last(x => x.Role == ChatRole.User).Text);
        return json.RootElement.TryGetProperty("opening", out _)
            && json.RootElement.TryGetProperty("currentDraft", out _);
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var input = JsonSerializer.Deserialize<OpeningBlueprintDraftInput>(
            messages.Last(x => x.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        var current = input.PreviousProposal ?? input.CurrentDraft;
        var total = current.TotalMinutes ?? 60;
        var criteria = OpeningAssessmentScope.IncludedCriteria(input.Opening);
        var content =
            current.Sections.Count > 0
                ? current with
                {
                    Description =
                        "Refined reusable assessment structure and explicit role handoffs.",
                }
                : new OpeningBlueprintContent(
                    "Engineering interview",
                    "Opening-based assessment areas and role handoffs.",
                    total,
                    [
                        new(
                            "intro",
                            "PM introduction",
                            "Introduce the role and interview structure.",
                            "PM",
                            5,
                            []
                        ),
                        new(
                            "technical",
                            "Technical discussion",
                            "Explore the included assessment areas at the Opening's target depth.",
                            "Technical interviewer",
                            Math.Max(1, total - 20),
                            criteria
                        ),
                        new(
                            "pm",
                            "PM discussion",
                            "Discuss collaboration and delivery context.",
                            "PM",
                            10,
                            []
                        ),
                        new(
                            "candidate",
                            "Candidate questions",
                            "Leave space for candidate questions.",
                            "PM",
                            5,
                            []
                        ),
                    ]
                );
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(content, JsonSerializerOptions.Web)
            )
        )
        {
            FinishReason = ChatFinishReason.Stop,
            Usage = new()
            {
                InputTokenCount = 30,
                OutputTokenCount = 80,
                TotalTokenCount = 110,
            },
        };
    }
}

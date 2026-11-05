using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Openings;

namespace Umbrine.Server.Testing;

/// <summary>Disposable-host fixture; the native workflow, review and persistence path still execute.</summary>
public static class CandidateBriefFixtureResponses
{
    public static bool IsBrief(IEnumerable<ChatMessage> messages)
    {
        using var json = JsonDocument.Parse(messages.Last(x => x.Role == ChatRole.User).Text);
        return json.RootElement.TryGetProperty("candidateName", out _)
            && json.RootElement.TryGetProperty("sources", out _);
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var input = JsonSerializer.Deserialize<CandidateBriefDraftInput>(
            messages.Last(x => x.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        var sources =
            !string.IsNullOrWhiteSpace(input.Sources.CvText) ? new[] { "cv" }
            : !string.IsNullOrWhiteSpace(input.Sources.ScreeningNotes) ? new[] { "screening-notes" }
            : [];
        var content = input.PreviousProposal is { } previous
            ? previous with
            {
                Summary = previous.Summary + " Verify the reported experience through discussion.",
            }
            : new CandidateBriefContent(
                "Source claims are unverified preparation context; confirm relevant experience in the interview.",
                OpeningAssessmentScope
                    .IncludedCriteria(input.Opening)
                    .Select(slug => new CandidateBriefFinding(
                        slug,
                        "",
                        "The supplied sources do not establish proficiency; ask for concrete examples.",
                        sources
                    ))
                    .ToArray()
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

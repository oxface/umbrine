using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Server.Testing;

/// <summary>Disposable-host response only; native report review and persistence still execute.</summary>
public static class InterviewReportFixtureResponses
{
    public static bool IsReport(IEnumerable<ChatMessage> messages)
    {
        using var json = JsonDocument.Parse(messages.Last(x => x.Role == ChatRole.User).Text);
        return json.RootElement.TryGetProperty("candidateName", out _)
            && json.RootElement.TryGetProperty("criteria", out _)
            && json.RootElement.TryGetProperty("sources", out var sources)
            && sources.ValueKind == JsonValueKind.Array;
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var input = JsonSerializer.Deserialize<InterviewReportDraftInput>(
            messages.Last(x => x.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        var proposal = new InterviewReportContent(
            input.PreviousProposal is null
                ? "Review selected interview observations; unsupported areas remain unassessed."
                : "Revised private summary from current selected observations.",
            input
                .Criteria.Select(criterion => new InterviewReportFinding(
                    criterion.Slug,
                    null,
                    string.Join("\n", input.Sources.Select(source => source.Text)),
                    "A human must interpret the observations against this retained rubric.",
                    input.Sources.Select(source => source.Key).ToArray()
                ))
                .ToArray()
        );
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(proposal, JsonSerializerOptions.Web)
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

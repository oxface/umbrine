using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Umbrine.Server.Testing;

/// <summary>Deterministic transport for the isolated time-entry drafting journeys.</summary>
public static class TimeEntryDraftFixtureResponses
{
    private static readonly string[] MissingDetails =
    [
        "Which assigned project and reporting article should this work use?",
    ];

    public static bool IsTimeEntryDraft(IEnumerable<ChatMessage> messages)
    {
        using var json = JsonDocument.Parse(
            messages.Last(message => message.Role == ChatRole.User).Text
        );
        return json.RootElement.TryGetProperty("assistant", out var assistant)
            && assistant.ValueKind == JsonValueKind.String
            && assistant.ValueEquals("time-entry-drafting-v1");
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var history = messages.ToArray();
        using var json = JsonDocument.Parse(
            history.Last(message => message.Role == ChatRole.User).Text
        );
        var input = json.RootElement;
        var date = input.GetProperty("today").GetString()!;
        var instruction = input.GetProperty("instruction").GetString()!;
        var projects = input.GetProperty("projects").EnumerateArray().ToArray();
        var hasHistory = history.Any(message => message.Role == ChatRole.Assistant);
        var refining = instruction.Contains("90 minutes", StringComparison.OrdinalIgnoreCase);
        var entries = new List<object>();
        if (projects.Length > 0 && (!refining || hasHistory))
        {
            var atlas = projects.Single(item => item.GetProperty("name").ValueEquals("Atlas"));
            entries.Add(Entry(atlas, refining ? 1.5m : 2m));

            var mentoring = projects.SingleOrDefault(item =>
                item.GetProperty("name").ValueEquals("Mentoring")
            );
            if (mentoring.ValueKind == JsonValueKind.Object)
                entries.Add(Entry(mentoring, 1m));
        }

        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(
                    new
                    {
                        entries,
                        questions = entries.Count == 0 ? MissingDetails : Array.Empty<string>(),
                    }
                )
            )
        )
        {
            FinishReason = ChatFinishReason.Stop,
            Usage = new()
            {
                InputTokenCount = 60,
                OutputTokenCount = 45,
                TotalTokenCount = 105,
            },
        };

        object Entry(JsonElement project, decimal hours) =>
            new
            {
                workDate = date,
                projectId = instruction.Contains("invalid fixture", StringComparison.Ordinal)
                    ? Guid.Empty
                    : project.GetProperty("id").GetGuid(),
                articleId = project.GetProperty("articles")[0].GetProperty("id").GetGuid(),
                hours,
            };
    }
}

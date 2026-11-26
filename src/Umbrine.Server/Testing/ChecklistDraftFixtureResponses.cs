using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Umbrine.Server.Testing;

public static class ChecklistDraftFixtureResponses
{
    public static bool IsChecklistDraft(IEnumerable<ChatMessage> messages)
    {
        using var json = JsonDocument.Parse(messages.Last(item => item.Role == ChatRole.User).Text);
        return json.RootElement.TryGetProperty("assistant", out var value)
            && value.ValueKind == JsonValueKind.String
            && value.ValueEquals("personnel-checklist-drafting-v1");
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var history = messages.ToArray();
        using var json = JsonDocument.Parse(history.Last(item => item.Role == ChatRole.User).Text);
        var instruction = json.RootElement.GetProperty("instruction").GetString()!;
        var offboarding = json.RootElement.GetProperty("process").ValueEquals("Offboarding");
        var title = offboarding ? "Prepare handover summary" : "Prepare first-week agenda";
        if (
            instruction.Contains("shared", StringComparison.OrdinalIgnoreCase)
            && history.Any(item => item.Role == ChatRole.Assistant)
        )
            title = offboarding
                ? "Prepare shared handover summary"
                : "Prepare shared first-week agenda";

        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(new { titles = new[] { title } })
            )
        )
        {
            FinishReason = ChatFinishReason.Stop,
            Usage = new()
            {
                InputTokenCount = 60,
                OutputTokenCount = 12,
                TotalTokenCount = 72,
            },
        };
    }
}

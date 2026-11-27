using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Umbrine.Server.Testing;

public static class HandbookDraftFixtureResponses
{
    public static bool IsHandbookDraft(IEnumerable<ChatMessage> messages)
    {
        using var json = JsonDocument.Parse(messages.Last(item => item.Role == ChatRole.User).Text);
        return json.RootElement.TryGetProperty("assistant", out var value)
            && value.ValueKind == JsonValueKind.String
            && value.ValueEquals("handbook-markdown-drafting-v1");
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var history = messages.ToArray();
        using var json = JsonDocument.Parse(history.Last(item => item.Role == ChatRole.User).Text);
        var instruction = json.RootElement.GetProperty("instruction").GetString()!;
        var existing = json.RootElement.GetProperty("editorMarkdown").GetString();
        var refine =
            json.RootElement.GetProperty("hasMatchingProposal").GetBoolean()
            && history.Any(item => item.Role == ChatRole.Assistant)
            && instruction.Contains("checklist", StringComparison.OrdinalIgnoreCase);
        var markdown = refine
            ? """
                ## Before working remotely

                - Choose up to two remote days per week.
                - Add your days to the team calendar by Monday at noon.
                - Ask your manager before changing an agreed day.

                ## Customer workshops

                Attend scheduled on-site workshops unless your manager approves an exception.
                """
            : """
                ## Plan your remote days

                You may work remotely up to two days per week. Add your days to the team calendar
                by Monday at noon, and ask your manager before changing an agreed day.

                ## Customer workshops

                Attend scheduled on-site workshops unless your manager approves an exception.
                """;
        if (!string.IsNullOrWhiteSpace(existing))
            markdown = $"{existing}\n\n{markdown}";

        return new(new ChatMessage(ChatRole.Assistant, JsonSerializer.Serialize(new { markdown })))
        {
            FinishReason = ChatFinishReason.Stop,
            Usage = new()
            {
                InputTokenCount = 125,
                OutputTokenCount = 82,
                TotalTokenCount = 207,
            },
        };
    }
}

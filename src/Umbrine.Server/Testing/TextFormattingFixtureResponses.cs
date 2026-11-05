using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Contracts;

namespace Umbrine.Server.Testing;

/// <summary>Disposable-host transport fixture; production authorization, allowance and MAF execution remain active.</summary>
public static class TextFormattingFixtureResponses
{
    public static bool IsFormatting(IEnumerable<ChatMessage> messages)
    {
        using var json = JsonDocument.Parse(messages.Last(x => x.Role == ChatRole.User).Text);
        return json.RootElement.TryGetProperty("sourceText", out _);
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var input = JsonSerializer.Deserialize<TextFormattingRequest>(
            messages.Last(x => x.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        var markdown = input.PreviousMarkdown is { Length: > 0 } previous
            ? previous.Replace("## Source text", "## Formatted source", StringComparison.Ordinal)
            : "## Source text\n\n" + input.SourceText;
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(new FormattedText(markdown), JsonSerializerOptions.Web)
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

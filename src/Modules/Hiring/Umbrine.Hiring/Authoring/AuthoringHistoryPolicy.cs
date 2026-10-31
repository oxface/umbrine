using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Compaction;
using Microsoft.Extensions.AI;

namespace Umbrine.Hiring.Authoring;

/// <summary>Bounds assistant working history independently of the visible conversation's lifetime.</summary>
internal static class AuthoringHistoryPolicy
{
    private const int MaximumWorkingTokens = 131072;

    /// <summary>Caps stored user turns independently of working-context compaction and inference allowance.</summary>
    internal const int MaximumConversationTurns = 100;

    /// <summary>Admits the complete current input using the same native token estimate as history compaction.</summary>
    /// <remarks>Rejects oversized input without truncating it. This estimate excludes retained history, static instructions and tool schemas.</remarks>
    internal static ChatMessage CreateInputMessage(string serializedInput)
    {
        var message = new ChatMessage(ChatRole.User, serializedInput);
#pragma warning disable MAAI001 // Use the pinned native compaction estimator for consistent input admission.
        var index = new CompactionMessageIndex([]);
        index.AddGroup(CompactionGroupKind.User, [message]);
        if (index.TotalTokenCount > MaximumWorkingTokens)
            throw new ArgumentException("Combined authoring input exceeds 128K estimated tokens.");
#pragma warning restore MAAI001
        return message;
    }

    /// <summary>Creates a native reducer that retains recent complete user turns, including their tool exchanges.</summary>
    /// <remarks>
    /// Retains up to 24 turns, reducing sooner above 128K estimated history tokens while preserving
    /// the newest two turns. This is a retention threshold, not a hard limit on a single request or
    /// an in-flight tool loop. Reduction makes no model calls and never edits the visible transcript.
    /// </remarks>
    internal static IChatReducer CreateReducer()
    {
#pragma warning disable MAAI001 // Native compaction is experimental in the pinned MAF version.
        return new SlidingWindowCompactionStrategy(
            CompactionTriggers.Any(
                CompactionTriggers.TurnsExceed(24),
                CompactionTriggers.TokensExceed(MaximumWorkingTokens)
            ),
            minimumPreservedTurns: 2
        ).AsChatReducer();
#pragma warning restore MAAI001
    }

    internal static ChatHistoryProvider CreateInMemoryProvider() =>
        new InMemoryChatHistoryProvider(
            new()
            {
                ChatReducer = CreateReducer(),
                ReducerTriggerEvent = InMemoryChatHistoryProviderOptions
                    .ChatReducerTriggerEvent
                    .AfterMessageAdded,
            }
        );
}

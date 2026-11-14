using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Umbrine.Inference.Authoring;

namespace Umbrine.Hiring.Authoring;

/// <summary>Retains Hiring's authoring policy entry points while sharing bounded native history.</summary>
internal static class AuthoringHistoryPolicy
{
    internal const int MaximumConversationTurns = AgentHistoryPolicy.MaximumConversationTurns;

    internal static ChatMessage CreateInputMessage(string serializedInput) =>
        AgentHistoryPolicy.CreateInputMessage(serializedInput);

    internal static IChatReducer CreateReducer() => AgentHistoryPolicy.CreateReducer();

    internal static ChatHistoryProvider CreateInMemoryProvider() =>
        AgentHistoryPolicy.CreateInMemoryProvider();
}

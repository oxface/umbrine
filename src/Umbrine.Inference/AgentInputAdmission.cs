using Microsoft.Agents.AI.Compaction;
using Microsoft.Extensions.AI;

namespace Umbrine.Inference;

/// <summary>Admits complete task input using MAF's native token estimate without truncating source text.</summary>
public static class AgentInputAdmission
{
    public static ChatMessage CreateMessage(string serializedInput)
    {
        var message = new ChatMessage(ChatRole.User, serializedInput);
#pragma warning disable MAAI001 // Use the pinned native compaction estimator for consistent input admission.
        var index = new CompactionMessageIndex([]);
        index.AddGroup(CompactionGroupKind.User, [message]);
        if (index.TotalTokenCount > 131072)
            throw new ArgumentException("Combined authoring input exceeds 128K estimated tokens.");
#pragma warning restore MAAI001
        return message;
    }
}

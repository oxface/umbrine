using Microsoft.Extensions.AI;

namespace Umbrine.Inference;

/// <summary>Provides configured native chat clients to feature-owned agents, independently of business admission and allowance.</summary>
public interface IInferenceChatClients
{
    bool IsAvailable { get; }
    IChatClient Create(string model);
}

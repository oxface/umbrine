using Microsoft.Extensions.AI;

namespace Umbrine.Hiring.Authoring;

public interface IHiringChatClientFactory
{
    bool IsAvailable { get; }
    IChatClient Create(string model);
}

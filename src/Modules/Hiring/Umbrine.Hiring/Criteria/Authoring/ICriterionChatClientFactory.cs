using Microsoft.Extensions.AI;

namespace Umbrine.Hiring.Criteria.Authoring;

public interface ICriterionChatClientFactory
{
    bool IsAvailable { get; }
    IChatClient Create(string model);
}

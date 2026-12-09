using Microsoft.Extensions.AI;
using Umbrine.Inference.Allowance;

namespace Umbrine.Inference;

/// <summary>Provides configured native chat clients to feature-owned agents.</summary>
/// <remarks>
/// Feature code creates clients with <see cref="CreateMetered"/>, so every provider call reserves
/// the organization and installation allowance and is journaled. <see cref="Create"/> returns the
/// raw provider client for hosts and evaluations; an architecture test rejects module calls to it.
/// </remarks>
public interface IInferenceChatClients
{
    bool IsAvailable { get; }

    /// <summary>Creates the raw provider client, without business admission or allowance.</summary>
    IChatClient Create(string model);

    /// <summary>Creates a client whose every call reserves <paramref name="organization"/>'s allowance first.</summary>
    IChatClient CreateMetered(string model, IInferenceAllowance allowance, Guid organization) =>
        new AllowanceChatClient(Create(model), allowance, organization);
}

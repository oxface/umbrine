using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings.Authoring;

/// <summary>Provides tracked Opening state and adoption within a caller-owned transaction.</summary>
internal interface IOpeningAuthoring
{
    /// <summary>Requires maintenance and source viewing, returning tracked state scoped to this request.</summary>
    Task<OpeningAuthoringTarget> GetTargetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Flushes adopted fields and audit, including explicitly adopted scope and preserving saved Background notes.</summary>
    /// <remarks>Requires a caller-owned transaction; does not commit. The caller must check captured source/version state
    /// and hold the adopted sources' locks. A new or changed target outside its effective rubric throws
    /// <see cref="HiringValidationException"/> before any change is tracked.</remarks>
    Task<OpeningDetail> ApplyProposalAsync(
        OpeningAuthoringTarget target,
        OpeningDraft content,
        Guid conversationId,
        CancellationToken cancellationToken
    );
}

internal sealed record OpeningAuthoringTarget(Opening Opening, OpeningDetail Detail);

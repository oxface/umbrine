using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

/// <summary>Provides tracked Opening type state and proposal adoption within Hiring.</summary>
internal interface IOpeningTypeAuthoring
{
    /// <summary>Requires type maintenance authority and loads its tracked aggregate and optional draft in the current organization.</summary>
    Task<OpeningTypeAuthoringTarget> GetTargetAsync(
        string slug,
        CancellationToken cancellationToken
    );

    /// <summary>Applies type fields and exact criterion references while preserving saved Background notes.</summary>
    /// <remarks>Requires a caller-owned transaction and type maintenance plus criterion viewing authority. Flushes tracked changes and audit without committing. Criterion drafts must already be staged in that transaction.</remarks>
    Task<OpeningTypeDetail> ApplyProposalAsync(
        OpeningTypeAuthoringTarget target,
        OpeningTypeProposal proposal,
        IReadOnlyList<OpeningTypeCriterionReference> references,
        Guid conversationId,
        CancellationToken cancellationToken
    );
}

/// <summary>Tracked type and draft state that belongs to one scoped authoring operation.</summary>
internal sealed record OpeningTypeAuthoringTarget(
    OpeningType OpeningType,
    OpeningTypeRevisionRow? CurrentDraft
);

using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Openings.Blueprints.Authoring;

/// <summary>Request-scoped tracked blueprint state and authorized adoption inside the caller's transaction.</summary>
internal interface IOpeningBlueprintAuthoring
{
    Task<OpeningBlueprintTarget> GetTargetAsync(
        string openingSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Checks current sources and versions, then flushes business/audit state without committing the caller's transaction.</summary>
    Task<OpeningBlueprintDetail> ApplyProposalAsync(
        OpeningBlueprintTarget target,
        OpeningBlueprintContent proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    );
}

internal sealed record OpeningBlueprintTarget(
    Guid OpeningId,
    OpeningDetail Opening,
    OpeningBlueprint? Blueprint
)
{
    internal long Version => Blueprint?.Version ?? 0;
    internal OpeningBlueprintContent Content => Blueprint?.ToContent() ?? new("", "", null, []);
    internal string Context => Blueprint?.Context ?? "";
    internal string SourceVersion => OpeningBlueprintQueries.SourceVersion(Opening);
}

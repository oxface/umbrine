using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.Workflows;

namespace Umbrine.Hiring.Considerations.Preparation.Authoring;

/// <summary>Request-scoped authorized preparation target; the conversation caller owns transaction and checkpoint lifetime.</summary>
internal interface IInterviewPreparationAuthoring
{
    Task<InterviewPreparationTarget> GetTargetAsync(
        string considerationSlug,
        CancellationToken cancellationToken,
        int activityKey = 0
    );

    /// <summary>Flushes preparation and audit in the caller's serializable transaction, without committing.</summary>
    Task<InterviewPreparationDetail> ApplyProposalAsync(
        InterviewPreparationTarget target,
        InterviewPreparationProposal proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    );
}

internal sealed record InterviewPreparationTarget(
    ConsiderationDetail Case,
    Guid ConsiderationId,
    int ActivityKey,
    InterviewPreparation? Preparation,
    OpeningBlueprintDetail Blueprint,
    OpeningInterviewerPoolDetail Pool,
    IReadOnlyList<PreparationMaterialSource> Materials,
    string SourceVersion,
    CandidateBriefContent Brief,
    bool IsBriefStale,
    bool RequiresLibraryQuestion = false
)
{
    internal IReadOnlyList<HiringKitQuestion> KitQuestions { get; init; } = [];
    internal long Version => Preparation?.Version ?? 0;
    internal InterviewPreparationDetail Detail => InterviewPreparationService.ToDetail(this);
}

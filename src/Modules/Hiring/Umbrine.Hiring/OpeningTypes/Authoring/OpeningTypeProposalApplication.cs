using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

// Participates in the conversation caller's transaction; never commits independently.
internal sealed class OpeningTypeProposalApplication(
    CriterionSuggestionApplication criteria,
    IOpeningTypeAuthoring authoring
)
{
    internal async Task<OpeningTypeProposalApplicationResult> ApplyAsync(
        OpeningTypeAuthoringTarget authoringTarget,
        OpeningTypeConversationRow conversation,
        CancellationToken cancellationToken
    )
    {
        var proposal = conversation.Proposal ?? throw new HiringConflictException();
        var applied = await criteria.ApplyAsync(
            proposal.Criteria.ToArray(),
            new ObservedCriterionReferences(conversation.Catalogue),
            conversation.Id,
            cancellationToken
        );
        var references = applied
            .Select(x => new OpeningTypeCriterionReference(x.CriterionSlug!, x.Revision!.Value))
            .ToArray();
        var detail = await authoring.ApplyProposalAsync(
            authoringTarget,
            proposal,
            references,
            conversation.Id,
            cancellationToken
        );
        return new(detail, proposal with { Criteria = applied.ToList() });
    }
}

internal sealed record OpeningTypeProposalApplicationResult(
    OpeningTypeDetail OpeningType,
    OpeningTypeProposal Proposal
);

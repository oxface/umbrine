using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

/// <summary>Admits a complete batch against its fixed count, selected rubric and current library context.</summary>
public static class InterviewContentBatchRules
{
    public static void ValidateProposal(
        InterviewContentBatchProposal proposal,
        int expectedCount,
        IReadOnlyList<InterviewCriterionSource> sources,
        InterviewContentAvoidanceContext library
    )
    {
        if (
            expectedCount is < 1 or > 10
            || proposal?.Items is null
            || proposal.Items.Count != expectedCount
        )
            throw new HiringValidationException("hiring.content.invalid");
        foreach (var item in proposal.Items)
        {
            InterviewContentRules.ValidateProposal(item, sources);
        }

        InterviewContentOverlapRules.Validate(proposal.Items, library);
    }
}

using System.Text;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

/// <summary>Exact normalized repetition is a hard guard; semantic equivalence is also supplied to the agent and evaluated by judges.</summary>
public static class InterviewContentOverlapRules
{
    public static void Validate(
        IReadOnlyList<InterviewContentProposal> proposals,
        InterviewContentAvoidanceContext? library
    )
    {
        var prompts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in library?.Existing ?? [])
            prompts.Add(Normalize(item.Content.Text.Prompt));
        foreach (var item in library?.Excluded ?? [])
            prompts.Add(Normalize(item.Content.Text.Prompt));
        foreach (var proposal in proposals)
            if (!prompts.Add(Normalize(proposal.Text.Prompt)))
                throw new HiringValidationException("hiring.content.duplicate");
    }

    private static string Normalize(string text) =>
        string.Join(
                ' ',
                text.Normalize(NormalizationForm.FormKC)
                    .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            )
            .ToUpperInvariant();
}

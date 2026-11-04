using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

/// <summary>Draft bounds and publication invariants shared by manual and assisted authoring.</summary>
public static class InterviewContentRules
{
    public static void ValidateText(InterviewContentText text, bool complete)
    {
        if (
            text is null
            || text.EstimatedMinutes is <= 0 or > 1440
            || text.TechnologyContext?.Length > 8000
            || text.Name is null
            || text.Name.Length > 200
            || new[]
            {
                text.Prompt,
                text.Concepts,
                text.PositiveSignals,
                text.RedFlags,
                text.FollowUps,
            }.Any(value => value is null || value.Length > 64000)
            || (
                complete
                && (string.IsNullOrWhiteSpace(text.Name) || string.IsNullOrWhiteSpace(text.Prompt))
            )
        )
            throw new HiringValidationException("hiring.content.invalid");
    }

    public static void ValidateDraft(InterviewContentDraft draft, string context)
    {
        if (
            draft is null
            || !Enum.IsDefined(draft.Kind)
            || context is null
            || context.Length > 128000
        )
            throw new HiringValidationException("hiring.content.invalid");
        ValidateReferences(draft.Criteria);
        ValidateText(draft.Text, complete: false);
    }

    /// <summary>Admits text and level guidance only for the exact selected revisions.</summary>
    public static void ValidateProposal(
        InterviewContentProposal proposal,
        IReadOnlyList<InterviewCriterionSource> sources
    )
    {
        if (proposal is null)
            throw new HiringValidationException("hiring.content.invalid");
        ValidateReferences(proposal.Criteria);
        ValidateText(proposal.Text, complete: true);
        if (
            proposal.Criteria.Count != sources.Count
            || proposal.Criteria.Any(reference =>
                !sources.Any(source =>
                    source.CriterionSlug == reference.CriterionSlug
                    && source.Revision == reference.Revision
                )
            )
        )
            throw new HiringValidationException("hiring.content.invalid");
        if (
            proposal.Criteria.Any(reference =>
                reference.LevelGuidance.Any(guidance =>
                    !sources
                        .Single(source => source.CriterionSlug == reference.CriterionSlug)
                        .Content.Levels.Any(level => level.Key == guidance.LevelKey)
                )
            )
        )
            throw new HiringValidationException("hiring.content.level-invalid");
    }

    internal static void ValidateReferences(IReadOnlyList<InterviewCriterionReference> references)
    {
        if (
            references is null
            || references.Count > 30
            || references.Any(reference =>
                reference is null
                || string.IsNullOrWhiteSpace(reference.CriterionSlug)
                || reference.CriterionSlug.Length > 100
                || reference.Revision < 1
                || reference.LevelGuidance is null
                || reference.LevelGuidance.Count > 30
                || reference.LevelGuidance.Any(guidance =>
                    guidance is null
                    || string.IsNullOrWhiteSpace(guidance.LevelKey)
                    || guidance.LevelKey.Length > 100
                    || guidance.Signals is null
                    || guidance.Signals.Length > 64000
                    || guidance.FollowUps is null
                    || guidance.FollowUps.Length > 64000
                )
                || reference
                    .LevelGuidance.Select(guidance => guidance.LevelKey)
                    .Distinct(StringComparer.Ordinal)
                    .Count() != reference.LevelGuidance.Count
            )
            || references
                .Select(reference => reference.CriterionSlug)
                .Distinct(StringComparer.Ordinal)
                .Count() != references.Count
        )
            throw new HiringValidationException("hiring.content.invalid");
    }

    public static void ValidatePublished(InterviewContentDraft draft)
    {
        ValidateDraft(draft, "");
        ValidateText(draft.Text, complete: true);
        if (draft.Criteria.Count == 0)
            throw new HiringValidationException("hiring.content.criteria-required");
    }
}

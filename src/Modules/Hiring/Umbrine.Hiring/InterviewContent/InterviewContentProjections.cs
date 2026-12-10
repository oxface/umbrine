using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

internal static class InterviewContentProjections
{
    internal static InterviewContentProposal ToProposal(this InterviewContentRevisionRow revision)
    {
        var draft = revision.ToDraft();
        return new(draft.Text, draft.Criteria);
    }

    internal static InterviewContentDraft ToDraft(this InterviewContentRevisionRow revision) =>
        new(
            revision.Kind,
            revision.Text,
            revision
                .Criteria.OrderBy(reference => reference.Position)
                .Select(reference => new InterviewCriterionReference(
                    reference.CriterionSlug,
                    reference.CriterionRevision,
                    reference
                        .LevelGuidance.OrderBy(level => level.Position)
                        .Select(level => new InterviewLevelGuidance(
                            level.LevelKey,
                            level.Signals,
                            level.FollowUps
                        ))
                        .ToArray()
                ))
                .ToArray()
        );

    internal static InterviewContentRevision ToDetail(this InterviewContentRevisionRow revision) =>
        new(
            revision.Number,
            revision.ToDraft(),
            revision.Context,
            revision.IsPublished,
            revision.PublishedAt
        );

    internal static InterviewContentProposal ToProposal(
        this InterviewContentExclusionRow exclusion
    ) =>
        new(
            exclusion.Text,
            exclusion
                .Criteria.OrderBy(reference => reference.Position)
                .Select(reference => new InterviewCriterionReference(
                    reference.CriterionSlug,
                    reference.CriterionRevision,
                    reference
                        .LevelGuidance.OrderBy(level => level.Position)
                        .Select(level => new InterviewLevelGuidance(
                            level.LevelKey,
                            level.Signals,
                            level.FollowUps
                        ))
                        .ToArray()
                ))
                .ToArray()
        );

    internal static InterviewContentExclusion ToDetail(
        this InterviewContentExclusionRow exclusion
    ) => new(exclusion.Id, exclusion.ToProposal(), exclusion.Reason, exclusion.CreatedAt);

    /// <summary>Withholds a snapshot that links criteria unless the author can currently view criteria.</summary>
    internal static InterviewContentExclusionEntry ToEntry(
        this InterviewContentExclusionRow exclusion,
        bool canViewCriteria
    ) =>
        new(
            exclusion.Id,
            canViewCriteria || exclusion.Criteria.Count == 0 ? exclusion.ToProposal() : null,
            exclusion.Reason,
            exclusion.CreatedAt
        );
}

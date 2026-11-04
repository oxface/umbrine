using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

internal sealed class ExcludedContentCriterion
{
    public Guid OrganizationId { get; private set; }
    public Guid ExclusionId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public int CriterionRevision { get; private set; }
    public int Position { get; private set; }
    private readonly List<ExcludedContentGuidance> guidance = [];

    internal static ExcludedContentCriterion Create(
        Guid organization,
        Guid exclusion,
        InterviewCriterionReference content,
        int position
    )
    {
        var criterion = new ExcludedContentCriterion
        {
            OrganizationId = organization,
            ExclusionId = exclusion,
            CriterionSlug = content.CriterionSlug,
            CriterionRevision = content.Revision,
            Position = position,
        };
        criterion.guidance.AddRange(
            content.LevelGuidance.Select(
                (level, index) =>
                    ExcludedContentGuidance.Create(
                        organization,
                        exclusion,
                        content.CriterionSlug,
                        level,
                        index
                    )
            )
        );
        return criterion;
    }

    public IReadOnlyList<ExcludedContentGuidance> LevelGuidance => guidance.AsReadOnly();
}

internal sealed class ExcludedContentGuidance
{
    public Guid OrganizationId { get; private set; }
    public Guid ExclusionId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public string LevelKey { get; private set; } = "";
    public string Signals { get; private set; } = "";
    public string FollowUps { get; private set; } = "";
    public int Position { get; private set; }

    internal static ExcludedContentGuidance Create(
        Guid organization,
        Guid exclusion,
        string criterion,
        InterviewLevelGuidance content,
        int position
    ) =>
        new()
        {
            OrganizationId = organization,
            ExclusionId = exclusion,
            CriterionSlug = criterion,
            LevelKey = content.LevelKey,
            Signals = content.Signals,
            FollowUps = content.FollowUps,
            Position = position,
        };
}

using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

internal sealed class ContentCriterion
{
    public Guid OrganizationId { get; private set; }
    public Guid ItemId { get; private set; }
    public int ContentRevision { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public int CriterionRevision { get; private set; }
    public int Position { get; private set; }
    private List<ContentLevelGuidance> guidance = [];

    public IReadOnlyList<ContentLevelGuidance> LevelGuidance => guidance.AsReadOnly();

    internal static ContentCriterion Create(
        Guid organization,
        Guid item,
        int revision,
        InterviewCriterionReference content,
        int position
    ) =>
        new()
        {
            OrganizationId = organization,
            ItemId = item,
            ContentRevision = revision,
            CriterionSlug = content.CriterionSlug,
            CriterionRevision = content.Revision,
            Position = position,
            guidance = content
                .LevelGuidance.Select(
                    (level, index) =>
                        ContentLevelGuidance.Create(
                            organization,
                            item,
                            revision,
                            content.CriterionSlug,
                            level,
                            index
                        )
                )
                .ToList(),
        };
}

internal sealed class ContentLevelGuidance
{
    public Guid OrganizationId { get; private set; }
    public Guid ItemId { get; private set; }
    public int ContentRevision { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public string LevelKey { get; private set; } = "";
    public string Signals { get; private set; } = "";
    public string FollowUps { get; private set; } = "";
    public int Position { get; private set; }

    internal static ContentLevelGuidance Create(
        Guid organization,
        Guid item,
        int revision,
        string criterion,
        InterviewLevelGuidance content,
        int position
    ) =>
        new()
        {
            OrganizationId = organization,
            ItemId = item,
            ContentRevision = revision,
            CriterionSlug = criterion,
            LevelKey = content.LevelKey,
            Signals = content.Signals,
            FollowUps = content.FollowUps,
            Position = position,
        };
}

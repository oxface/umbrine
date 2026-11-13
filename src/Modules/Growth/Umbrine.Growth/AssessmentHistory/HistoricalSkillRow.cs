using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessmentHistory;

internal sealed class HistoricalSkillRow
{
    public Guid OrganizationId { get; private set; }
    public Guid AssessmentId { get; private set; }
    public int Position { get; private set; }
    public string Key { get; private set; } = "";
    public string SourceLocation { get; private set; } = "";
    public string Category { get; private set; } = "";
    public string SkillName { get; private set; } = "";
    public string RequiredLevel { get; private set; } = "";
    public string? AssessedLevel { get; private set; }
    public string RubricReference { get; private set; } = "";
    public string Narrative { get; private set; } = "";
    public string PreviousFindings { get; private set; } = "";
    public string NewEvidence { get; private set; } = "";
    public string RemainingGaps { get; private set; } = "";
    public string[] LevelOrder { get; private set; } = [];
    private List<HistoricalSkillContributionRow> contributions = [];
    private List<HistoricalExperienceRow> experience = [];
    public IReadOnlyList<HistoricalSkillContributionRow> Contributions =>
        contributions.AsReadOnly();
    public IReadOnlyList<HistoricalExperienceRow> Experience => experience.AsReadOnly();

    internal static HistoricalSkillRow Create(
        HistoricalAssessment owner,
        HistoricalSkillResult content,
        int position
    )
    {
        var row = new HistoricalSkillRow
        {
            OrganizationId = owner.OrganizationId,
            AssessmentId = owner.Id,
            Position = position,
            Key = content.Key,
            SourceLocation = content.SourceLocation,
            Category = content.Category,
            SkillName = content.SkillName,
            RequiredLevel = content.RequiredLevel,
            AssessedLevel = content.AssessedLevel,
            RubricReference = content.RubricReference,
            Narrative = content.Narrative,
            PreviousFindings = content.PreviousFindings,
            NewEvidence = content.NewEvidence,
            RemainingGaps = content.RemainingGaps,
            LevelOrder = content.LevelOrder.ToArray(),
        };
        row.contributions = content
            .Contributions.Select(
                (item, index) => HistoricalSkillContributionRow.Create(row, item, index)
            )
            .ToList();
        row.experience = content
            .Experience.Select((item, index) => HistoricalExperienceRow.Create(row, item, index))
            .ToList();
        return row;
    }
}

internal sealed class HistoricalSkillContributionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid AssessmentId { get; private set; }
    public string SkillKey { get; private set; } = "";
    public int Position { get; private set; }
    public string ParticipantKey { get; private set; } = "";
    public string? AssessedLevel { get; private set; }
    public string Narrative { get; private set; } = "";

    internal static HistoricalSkillContributionRow Create(
        HistoricalSkillRow owner,
        HistoricalSkillContribution content,
        int position
    ) =>
        new()
        {
            OrganizationId = owner.OrganizationId,
            AssessmentId = owner.AssessmentId,
            SkillKey = owner.Key,
            Position = position,
            ParticipantKey = content.ParticipantKey,
            AssessedLevel = content.AssessedLevel,
            Narrative = content.Narrative,
        };
}

internal sealed class HistoricalExperienceRow
{
    public Guid OrganizationId { get; private set; }
    public Guid AssessmentId { get; private set; }
    public string SkillKey { get; private set; } = "";
    public int Position { get; private set; }
    public string Key { get; private set; } = "";
    public decimal? Xp { get; private set; }
    public string Scope { get; private set; } = "";
    public string Evidence { get; private set; } = "";
    public string SourceLocation { get; private set; } = "";

    internal static HistoricalExperienceRow Create(
        HistoricalSkillRow owner,
        HistoricalExperienceClaim content,
        int position
    ) =>
        new()
        {
            OrganizationId = owner.OrganizationId,
            AssessmentId = owner.AssessmentId,
            SkillKey = owner.Key,
            Position = position,
            Key = content.Key,
            Xp = content.Xp,
            Scope = content.Scope,
            Evidence = content.Evidence,
            SourceLocation = content.SourceLocation,
        };
}

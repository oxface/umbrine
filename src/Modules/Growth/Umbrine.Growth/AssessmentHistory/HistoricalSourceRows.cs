using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessmentHistory;

internal sealed class HistoricalParticipantRow
{
    public Guid OrganizationId { get; private set; }
    public Guid AssessmentId { get; private set; }
    public int Position { get; private set; }
    public string Key { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Role { get; private set; } = "";

    internal static HistoricalParticipantRow Create(
        HistoricalAssessment owner,
        HistoricalParticipant content,
        int position
    ) =>
        new()
        {
            OrganizationId = owner.OrganizationId,
            AssessmentId = owner.Id,
            Position = position,
            Key = content.Key,
            Name = content.Name,
            Role = content.Role,
        };
}

internal sealed class HistoricalConclusionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid AssessmentId { get; private set; }
    public int Position { get; private set; }
    public string Key { get; private set; } = "";
    public string? ParticipantKey { get; private set; }
    public string Section { get; private set; } = "";
    public string Text { get; private set; } = "";
    public string SourceLocation { get; private set; } = "";

    internal static HistoricalConclusionRow Create(
        HistoricalAssessment owner,
        HistoricalConclusion content,
        int position
    ) =>
        new()
        {
            OrganizationId = owner.OrganizationId,
            AssessmentId = owner.Id,
            Position = position,
            Key = content.Key,
            ParticipantKey = content.ParticipantKey,
            Section = content.Section,
            Text = content.Text,
            SourceLocation = content.SourceLocation,
        };
}

internal sealed class HistoricalReportedSummaryRow
{
    public Guid OrganizationId { get; private set; }
    public Guid AssessmentId { get; private set; }
    public int Position { get; private set; }
    public string Category { get; private set; } = "";
    public int Exceeds { get; private set; }
    public int Meets { get; private set; }
    public int Below { get; private set; }
    public int Unassessed { get; private set; }

    internal static HistoricalReportedSummaryRow Create(
        HistoricalAssessment owner,
        HistoricalReportedSummary content,
        int position
    ) =>
        new()
        {
            OrganizationId = owner.OrganizationId,
            AssessmentId = owner.Id,
            Position = position,
            Category = content.Category,
            Exceeds = content.Exceeds,
            Meets = content.Meets,
            Below = content.Below,
            Unassessed = content.Unassessed,
        };
}

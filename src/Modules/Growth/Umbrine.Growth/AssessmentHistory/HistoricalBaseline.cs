using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessmentHistory;

internal sealed class HistoricalBaseline
{
    private HistoricalBaseline() { }

    internal HistoricalBaseline(
        HistoricalAssessment assessment,
        string skillKey,
        Guid user,
        string personName,
        DateTimeOffset requestedAt
    )
    {
        var skill = assessment.Skills.SingleOrDefault(x => x.Key == skillKey);
        if (
            assessment.State != HistoricalAssessmentState.Recorded
            || assessment.AsOf is not { } assessedOn
            || skill is null
            || string.IsNullOrWhiteSpace(skill.AssessedLevel)
        )
            throw new GrowthValidationException("growth.baseline.dated-rating-required");

        OrganizationId = assessment.OrganizationId;
        Id = Guid.CreateVersion7(requestedAt);
        AssessmentId = assessment.Id;
        AssessmentVersion = assessment.Version;
        PersonId = assessment.PersonId;
        PersonName = personName;
        RequestedBy = user;
        SourceSkillKey = skillKey;
        SourceName = assessment.SourceName;
        AssessedOn = assessedOn;
        SourceSkillName = skill.SkillName;
        SourceRating = skill.AssessedLevel;
        EvidenceJson = JsonSerializer.Serialize(
            new HistoricalBaselineEvidence(
                assessedOn,
                assessment.SourceName,
                assessment.SourceReference,
                skill.SkillName,
                skill.AssessedLevel,
                skill.SourceLocation,
                skill.RubricReference,
                skill.Narrative,
                skill.PreviousFindings,
                skill.NewEvidence,
                skill.RemainingGaps
            )
        );
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid AssessmentId { get; private set; }
    public long AssessmentVersion { get; private set; }
    public Guid PersonId { get; private set; }
    public string PersonName { get; private set; } = "";
    public Guid RequestedBy { get; private set; }
    public string SourceSkillKey { get; private set; } = "";
    public string SourceName { get; private set; } = "";
    public DateOnly AssessedOn { get; private set; }
    public string SourceSkillName { get; private set; } = "";
    public string SourceRating { get; private set; } = "";
    public string EvidenceJson { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public string? SkillSlug { get; private set; }
    public string? SkillName { get; private set; }
    public int? Revision { get; private set; }
    public string? LevelKey { get; private set; }
    public string? LevelLabel { get; private set; }
    public Guid? ConfirmedBy { get; private set; }
    public string? ConfirmedByName { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }

    internal HistoricalBaselineEvidence Evidence =>
        JsonSerializer.Deserialize<HistoricalBaselineEvidence>(EvidenceJson)!;

    internal HistoricalBaselineMapping? Mapping =>
        ConfirmedAt is { } at
            ? new(
                SkillSlug!,
                SkillName!,
                Revision!.Value,
                LevelKey!,
                LevelLabel!,
                ConfirmedByName!,
                at
            )
            : null;

    internal void Confirm(
        HistoricalAssessment assessment,
        long expectedVersion,
        HistoricalBaselineRubric rubric,
        HistoricalBaselineRubricLevel level,
        Guid reviewer,
        string reviewerName,
        DateTimeOffset confirmedAt
    )
    {
        if (
            Version != expectedVersion
            || ConfirmedAt is not null
            || assessment.State != HistoricalAssessmentState.Recorded
            || assessment.Version != AssessmentVersion
        )
            throw new GrowthConflictException();

        SkillSlug = rubric.SkillSlug;
        SkillName = rubric.SkillName;
        Revision = rubric.Revision;
        LevelKey = level.Key;
        LevelLabel = level.Label;
        ConfirmedBy = reviewer;
        ConfirmedByName = reviewerName;
        ConfirmedAt = confirmedAt;
        Version++;
    }
}

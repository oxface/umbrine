using System.Text.Json.Serialization;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<AssessorEvidenceKind>))]
public enum AssessorEvidenceKind
{
    ConfirmedSkill = 1,
    ConfirmedExperience = 2,
    PriorContribution = 3,
}

public sealed record AssessorEvidenceReference(
    AssessorEvidenceKind Kind,
    Guid SourceId,
    string SkillSlug
);

public sealed record AssessorEvidenceSummary(
    AssessorEvidenceKind Kind,
    string SkillSlug,
    string SkillName,
    int Revision,
    DateTimeOffset RecordedAt
);

public sealed record AssessorEvidenceChoice(
    AssessorEvidenceReference Reference,
    AssessorEvidenceSummary Summary,
    Guid ReviewId
);

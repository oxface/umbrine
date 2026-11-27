using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessorCapabilities;

internal sealed class AssessorCapabilityEvidence
{
    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public int Position { get; private set; }
    public AssessorEvidenceKind Kind { get; private set; }
    public Guid SourceId { get; private set; }
    public string SkillSlug { get; private set; } = "";
    public string SkillName { get; private set; } = "";
    public int Revision { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public Guid ReviewId { get; private set; }

    internal static AssessorCapabilityEvidence Create(
        AssessorCapabilityProfile profile,
        AssessorEvidenceChoice choice,
        int position
    ) =>
        new()
        {
            OrganizationId = profile.OrganizationId,
            PersonId = profile.PersonId,
            Position = position,
            Kind = choice.Reference.Kind,
            SourceId = choice.Reference.SourceId,
            SkillSlug = choice.Reference.SkillSlug,
            SkillName = choice.Summary.SkillName,
            Revision = choice.Summary.Revision,
            RecordedAt = choice.Summary.RecordedAt,
            ReviewId = choice.ReviewId,
        };
}

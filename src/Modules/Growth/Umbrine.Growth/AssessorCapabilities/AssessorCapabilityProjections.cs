using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessorCapabilities;

internal static class AssessorCapabilityProjections
{
    internal static AssessorEvidenceSummary ToSummary(this AssessorCapabilityEvidence evidence) =>
        new(
            evidence.Kind,
            evidence.SkillSlug,
            evidence.SkillName,
            evidence.Revision,
            evidence.RecordedAt
        );

    internal static AssessorEvidenceChoice ToChoice(this AssessorCapabilityEvidence evidence) =>
        new(
            new(evidence.Kind, evidence.SourceId, evidence.SkillSlug),
            evidence.ToSummary(),
            evidence.ReviewId
        );
}

using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.Openings;

internal sealed class OpeningRequirement
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public string? TargetLevelKey { get; private set; }
    public OpeningPriority? Priority { get; private set; }
    public string AssessmentNotes { get; private set; } = "";
    public bool IsExcluded { get; private set; }
    public int? RevisionOverride { get; private set; }
    public int Position { get; private set; }

    internal static OpeningRequirement Create(
        Guid organization,
        Guid opening,
        OpeningRequirementDraft content,
        int position
    ) =>
        new()
        {
            OrganizationId = organization,
            OpeningId = opening,
            CriterionSlug = content.CriterionSlug,
            TargetLevelKey = content.TargetLevelKey,
            Priority = content.Priority,
            AssessmentNotes = content.AssessmentNotes,
            IsExcluded = content.IsExcluded,
            RevisionOverride = content.RevisionOverride,
            Position = position,
        };
}

internal sealed class OpeningAdditionalCriterion
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public int Revision { get; private set; }
    public int Position { get; private set; }

    internal static OpeningAdditionalCriterion Create(
        Guid organization,
        Guid opening,
        OpeningTypeCriterionReference content,
        int position
    ) =>
        new()
        {
            OrganizationId = organization,
            OpeningId = opening,
            CriterionSlug = content.CriterionSlug,
            Revision = content.Revision,
            Position = position,
        };
}

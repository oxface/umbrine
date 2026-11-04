using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Hiring.Interviewers;

internal sealed class InterviewerQualificationEntry
{
    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public int Revision { get; private set; }
    public string MaximumLevelKey { get; private set; } = "";
    public string RubricFingerprint { get; private set; } = "";
    public string? TechnologyContext { get; private set; }

    internal static InterviewerQualificationEntry Create(
        Guid organization,
        Guid person,
        InterviewerQualification content
    ) =>
        new()
        {
            OrganizationId = organization,
            PersonId = person,
            CriterionSlug = content.CriterionSlug,
            Revision = content.Revision,
            MaximumLevelKey = content.MaximumLevelKey,
            RubricFingerprint = content.RubricFingerprint,
            TechnologyContext = content.TechnologyContext,
        };
}

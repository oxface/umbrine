namespace Umbrine.Growth.AssessorCapabilities;

internal sealed class AssessorCapabilitySkill
{
    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid SkillId { get; private set; }

    internal static AssessorCapabilitySkill Create(
        AssessorCapabilityProfile profile,
        Guid skillId
    ) =>
        new()
        {
            OrganizationId = profile.OrganizationId,
            PersonId = profile.PersonId,
            SkillId = skillId,
        };
}

internal sealed class AssessorCapabilityTag
{
    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid TagId { get; private set; }

    internal static AssessorCapabilityTag Create(AssessorCapabilityProfile profile, Guid tagId) =>
        new()
        {
            OrganizationId = profile.OrganizationId,
            PersonId = profile.PersonId,
            TagId = tagId,
        };
}

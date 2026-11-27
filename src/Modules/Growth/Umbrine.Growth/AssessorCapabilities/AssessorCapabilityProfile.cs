using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessorCapabilities;

internal sealed class AssessorCapabilityProfile
{
    private AssessorCapabilityProfile() { }

    internal AssessorCapabilityProfile(Guid organizationId, Guid personId)
    {
        OrganizationId = organizationId;
        PersonId = personId;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public long Version { get; private set; }
    private List<AssessorCapabilitySkill> skills = [];
    private List<AssessorCapabilityTag> taggedAreas = [];
    private List<AssessorCapabilityEvidence> evidence = [];
    public IReadOnlyList<AssessorCapabilitySkill> Skills => skills.AsReadOnly();
    public IReadOnlyList<AssessorCapabilityTag> TaggedAreas => taggedAreas.AsReadOnly();
    public IReadOnlyList<AssessorCapabilityEvidence> Evidence => evidence.AsReadOnly();

    internal void Update(
        SaveAssessorCapabilities request,
        IReadOnlyList<AssessorEvidenceChoice>? linkedEvidence
    )
    {
        if (Version != request.ExpectedVersion)
            throw new GrowthConflictException();

        ValidateSelections(request.SkillIds);
        ValidateSelections(request.TagIds);
        skills = request
            .SkillIds.Order()
            .Select(id => AssessorCapabilitySkill.Create(this, id))
            .ToList();
        taggedAreas = request
            .TagIds.Order()
            .Select(id => AssessorCapabilityTag.Create(this, id))
            .ToList();
        if (linkedEvidence is not null)
            evidence = linkedEvidence
                .Select(
                    (choice, position) => AssessorCapabilityEvidence.Create(this, choice, position)
                )
                .ToList();

        Version++;
    }

    private static void ValidateSelections(IReadOnlyList<Guid> ids)
    {
        if (
            ids is null
            || ids.Count > 50
            || ids.Any(id => id == Guid.Empty)
            || ids.Distinct().Count() != ids.Count
        )
            throw new GrowthValidationException("growth.assessor-capability.invalid");
    }
}

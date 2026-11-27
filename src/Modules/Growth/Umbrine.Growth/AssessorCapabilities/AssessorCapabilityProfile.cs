using System.Text.Json;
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
    public Guid[] SkillIds { get; private set; } = [];
    public Guid[] TagIds { get; private set; } = [];
    public JsonDocument? LinkedEvidence { get; private set; }

    internal IReadOnlyList<AssessorEvidenceChoice> Evidence =>
        LinkedEvidence?.Deserialize<AssessorEvidenceChoice[]>() ?? [];

    internal void Update(
        SaveAssessorCapabilities request,
        IReadOnlyList<AssessorEvidenceChoice>? evidence
    )
    {
        if (Version != request.ExpectedVersion)
            throw new GrowthConflictException();

        ValidateSelections(request.SkillIds);
        ValidateSelections(request.TagIds);
        SkillIds = request.SkillIds.Order().ToArray();
        TagIds = request.TagIds.Order().ToArray();
        if (evidence is not null)
            LinkedEvidence =
                evidence.Count == 0 ? null : JsonSerializer.SerializeToDocument(evidence);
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

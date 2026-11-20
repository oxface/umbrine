using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Considerations.Preparation;

internal sealed class InterviewPreparation
{
    public Guid OrganizationId { get; private set; }
    public Guid ConsiderationId { get; private set; }
    public int ActivityKey { get; private set; }
    public long Version { get; private set; }
    public string SourceVersion { get; private set; } = "";
    public string Name { get; private set; } = "";
    public int? TotalMinutes { get; private set; }
    private List<PreparedSection> sections = [];
    public IReadOnlyList<PreparedSection> Sections => sections.AsReadOnly();

    internal static InterviewPreparation Create(
        Guid organizationId,
        Guid considerationId,
        int activityKey = 0
    ) =>
        new()
        {
            OrganizationId = organizationId,
            ConsiderationId = considerationId,
            ActivityKey = activityKey,
        };

    internal void Save(SaveInterviewPreparation request, OpeningBlueprintContent blueprint)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        InterviewPreparationRules.Validate(request.Sections);
        if (
            !request
                .Sections.Select(x => x.SectionKey)
                .SequenceEqual(blueprint.Sections.Select(x => x.Key))
        )
            throw new HiringValidationException("hiring.preparation.invalid");

        Name = blueprint.Name;
        TotalMinutes = blueprint.TotalMinutes;
        sections = blueprint
            .Sections.Select(
                (section, position) =>
                    PreparedSection.Create(
                        OrganizationId,
                        ConsiderationId,
                        ActivityKey,
                        section,
                        request.Sections[position],
                        position
                    )
            )
            .ToList();
        SourceVersion = request.ExpectedSourceVersion;
        Version++;
    }
}

internal sealed class PreparedSection
{
    public Guid OrganizationId { get; private set; }
    public Guid ConsiderationId { get; private set; }
    public int ActivityKey { get; private set; }
    public string Key { get; private set; } = "";
    public int Position { get; private set; }
    public string Title { get; private set; } = "";
    public string Objective { get; private set; } = "";
    public string Responsibility { get; private set; } = "";
    public string DeliveryNotes { get; private set; } = "";
    public int? Minutes { get; private set; }
    private string[] criterionSlugs = [];
    private Guid[] participantIds = [];
    private List<PreparedMaterialRow> materials = [];
    public IReadOnlyList<string> CriterionSlugs => Array.AsReadOnly(criterionSlugs);
    public IReadOnlyList<Guid> ParticipantIds => Array.AsReadOnly(participantIds);
    public IReadOnlyList<PreparedMaterialRow> Materials => materials.AsReadOnly();

    internal static PreparedSection Create(
        Guid organizationId,
        Guid considerationId,
        int activityKey,
        OpeningBlueprintSection section,
        InterviewSectionSelection selection,
        int position
    ) =>
        new()
        {
            OrganizationId = organizationId,
            ConsiderationId = considerationId,
            ActivityKey = activityKey,
            Key = section.Key,
            Position = position,
            Title = section.Title,
            Objective = section.Objective,
            Responsibility = section.Responsibility,
            DeliveryNotes = selection.DeliveryNotes,
            Minutes = section.Minutes,
            criterionSlugs = section.CriterionSlugs.ToArray(),
            participantIds = selection.ParticipantIds.ToArray(),
            materials = selection
                .Materials.Select(
                    (item, index) =>
                        PreparedMaterialRow.Create(
                            organizationId,
                            considerationId,
                            activityKey,
                            section.Key,
                            item,
                            index
                        )
                )
                .ToList(),
        };
}

internal sealed class PreparedMaterialRow
{
    public Guid OrganizationId { get; private set; }
    public Guid ConsiderationId { get; private set; }
    public int ActivityKey { get; private set; }
    public string SectionKey { get; private set; } = "";
    public string Slug { get; private set; } = "";
    public int Revision { get; private set; }
    public Guid PersonId { get; private set; }
    public bool IsBackup { get; private set; }
    public string Rationale { get; private set; } = "";
    public string DiscussionGuide { get; private set; } = "";
    public int? PlannedMinutes { get; private set; }
    public int Position { get; private set; }

    internal static PreparedMaterialRow Create(
        Guid organizationId,
        Guid considerationId,
        int activityKey,
        string sectionKey,
        PreparedMaterial item,
        int position
    ) =>
        new()
        {
            OrganizationId = organizationId,
            ConsiderationId = considerationId,
            ActivityKey = activityKey,
            SectionKey = sectionKey,
            Slug = item.Slug,
            Revision = item.Revision,
            PersonId = item.PersonId,
            IsBackup = item.IsBackup,
            Rationale = item.Rationale,
            DiscussionGuide = item.DiscussionGuide ?? "",
            PlannedMinutes = item.PlannedMinutes,
            Position = position,
        };
}

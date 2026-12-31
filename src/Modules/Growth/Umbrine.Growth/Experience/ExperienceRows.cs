using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Experience;

internal sealed class ExperienceRow
{
    public Guid OrganizationId { get; set; }
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public long Version { get; set; } = 1;
    public bool IsArchived { get; set; }
    public string Title { get; set; } = "";
    public string Context { get; set; } = "";
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public string Frequency { get; set; } = "";
    public string Responsibilities { get; set; } = "";

    /// <summary>Whether the current content counts towards totals and review sources; recalculated on every edit.</summary>
    public bool IsComplete { get; private set; }
    private List<ExperienceSkillRow> skills = [];
    private List<ExperienceEvidenceRow> evidence = [];
    public IReadOnlyList<ExperienceSkillRow> Skills => skills.AsReadOnly();
    public IReadOnlyList<ExperienceEvidenceRow> Evidence => evidence.AsReadOnly();

    /// <summary>The single completeness rule: every narrative field is filled and at least one skill is estimated.</summary>
    private static bool Complete(ExperienceDraft content) =>
        !string.IsNullOrWhiteSpace(content.Title)
        && !string.IsNullOrWhiteSpace(content.Context)
        && !string.IsNullOrWhiteSpace(content.Frequency)
        && !string.IsNullOrWhiteSpace(content.Responsibilities)
        && content.Skills.Count > 0;

    internal void Edit(ExperienceDraft content, IReadOnlyDictionary<string, Guid> skillIds)
    {
        Title = content.Title.Trim();
        Context = content.Context;
        StartsOn = content.StartsOn;
        EndsOn = content.EndsOn;
        Frequency = content.Frequency;
        Responsibilities = content.Responsibilities;
        IsComplete = Complete(content);
        skills = content
            .Skills.Select(
                (skill, position) =>
                    new ExperienceSkillRow
                    {
                        OrganizationId = OrganizationId,
                        EntryId = Id,
                        Position = position,
                        SkillId = skillIds[skill.SkillSlug],
                        SkillSlug = skill.SkillSlug,
                        SkillName = skill.SkillName,
                        ActiveMonths = skill.ActiveMonths,
                    }
            )
            .ToList();
        evidence = content
            .Evidence.Select(
                (item, position) =>
                    new ExperienceEvidenceRow
                    {
                        OrganizationId = OrganizationId,
                        EntryId = Id,
                        Position = position,
                        Label = item.Label,
                        Url = item.Url,
                        SuppliedText = item.SuppliedText,
                    }
            )
            .ToList();
    }
}

internal sealed class ExperienceSkillRow
{
    public Guid OrganizationId { get; set; }
    public Guid EntryId { get; set; }
    public int Position { get; set; }
    public Guid SkillId { get; set; }
    public string SkillSlug { get; set; } = "";
    public string SkillName { get; set; } = "";
    public decimal ActiveMonths { get; set; }
}

internal sealed class ExperienceEvidenceRow
{
    public Guid OrganizationId { get; set; }
    public Guid EntryId { get; set; }
    public int Position { get; set; }
    public string Label { get; set; } = "";
    public string? Url { get; set; }
    public string SuppliedText { get; set; } = "";
}

internal sealed class ExperiencePolicyRow
{
    public Guid OrganizationId { get; set; }
    public int Revision { get; set; }
    public decimal ActiveMonthsPerXp { get; set; }
    public string Description { get; set; } = "";

    internal ExperiencePolicy Detail() => new(Revision, ActiveMonthsPerXp, Description);
}

internal sealed class ConfirmedExperienceRow
{
    public Guid OrganizationId { get; set; }
    public Guid ReviewId { get; set; }
    public Guid PersonId { get; set; }
    public string SkillSlug { get; set; } = "";
    public DateTimeOffset ConfirmedAt { get; set; }
    public JsonDocument Content { get; set; } = null!;
}

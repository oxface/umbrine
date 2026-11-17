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
    public JsonDocument Content { get; set; } = null!;

    internal ExperienceDetail Detail()
    {
        var content = Content.Deserialize<ExperienceDraft>()!;
        return new(
            Id,
            Version,
            IsArchived,
            content,
            decimal.Round(ExperienceMath.CalendarMonths(content.StartsOn, content.EndsOn), 4)
        );
    }

    internal ExperienceSnapshot Snapshot() =>
        new(Id, Version, Content.Deserialize<ExperienceDraft>()!);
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

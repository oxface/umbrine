using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Framework;

internal sealed class SkillTagRow
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Group { get; private set; } = "";
    public string NormalizedName { get; private set; } = "";
    public string NormalizedGroup { get; private set; } = "";
    public long Version { get; private set; }

    internal static SkillTagRow Create(
        Guid organization,
        DateTimeOffset now,
        string name,
        string group
    )
    {
        var row = new SkillTagRow { OrganizationId = organization, Id = Guid.CreateVersion7(now) };
        row.Edit(name, group);
        return row;
    }

    internal void EnsureVersionMatches(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();
    }

    internal void Edit(string name, string group)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || group.Length > 100)
            throw new GrowthValidationException("growth.tag.invalid");
        Name = name.Trim();
        Group = group.Trim();
        NormalizedName = Name.ToUpperInvariant();
        NormalizedGroup = Group.ToUpperInvariant();
        Version++;
    }
}

internal sealed class SkillTagAssignment
{
    public Guid OrganizationId { get; init; }
    public Guid SkillId { get; init; }
    public Guid TagId { get; init; }
}

using System.Security.Cryptography;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Framework;

internal sealed class Skill
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public bool IsArchived { get; private set; }
    public int? DraftNumber { get; private set; } = 1;
    public int? PublishedNumber { get; private set; }

    internal static Skill Create(Guid organization, DateTimeOffset now) =>
        new()
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            Slug = "skill-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
        };

    internal void EnsureVersionMatches(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();
    }

    internal void Save(SkillRevisionRow revision, SkillDraft content)
    {
        RequireActive();
        RequireDraft(revision);
        revision.Edit(content);
        Version++;
    }

    internal void Publish(SkillRevisionRow revision)
    {
        RequireActive();
        RequireDraft(revision);
        revision.Publish();
        PublishedNumber = revision.Number;
        DraftNumber = null;
        Version++;
    }

    internal SkillRevisionRow Revise(SkillRevisionRow published)
    {
        RequireActive();
        if (
            DraftNumber is not null
            || published.SkillId != Id
            || published.OrganizationId != OrganizationId
            || published.Number != PublishedNumber
            || !published.IsPublished
        )
            throw new GrowthConflictException();
        DraftNumber = published.Number + 1;
        Version++;
        return SkillRevisionRow.Create(
            this,
            DraftNumber.Value,
            published.ToDraft(),
            published.SourceText
        );
    }

    internal void Archive(long expectedVersion)
    {
        EnsureVersionMatches(expectedVersion);
        if (IsArchived || PublishedNumber is null)
            throw new GrowthConflictException();
        IsArchived = true;
        Version++;
    }

    internal void Restore(long expectedVersion)
    {
        EnsureVersionMatches(expectedVersion);
        if (!IsArchived)
            throw new GrowthConflictException();
        IsArchived = false;
        Version++;
    }

    internal void RequireActive()
    {
        if (IsArchived)
            throw new GrowthConflictException();
    }

    internal void RecordClassificationChange() => Version++;

    private void RequireDraft(SkillRevisionRow revision)
    {
        if (
            revision.OrganizationId != OrganizationId
            || revision.SkillId != Id
            || revision.Number != DraftNumber
        )
            throw new GrowthConflictException();
    }
}

internal sealed class SkillRevisionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid SkillId { get; private set; }
    public int Number { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    /// <summary>Raw import provenance; server-only, never assigned by draft edits or returned by reads.</summary>
    public string SourceText { get; private set; } = "";
    public bool IsPublished { get; private set; }
    private List<SkillLevel> levels = [];
    public IReadOnlyList<SkillLevel> Levels => levels.AsReadOnly();

    internal static SkillRevisionRow Create(
        Skill skill,
        int number,
        SkillDraft content,
        string sourceText
    )
    {
        var row = new SkillRevisionRow
        {
            OrganizationId = skill.OrganizationId,
            SkillId = skill.Id,
            Number = number,
            SourceText = sourceText,
        };
        row.Edit(content);
        return row;
    }

    internal void Edit(SkillDraft content)
    {
        if (IsPublished)
            throw new GrowthConflictException();
        FrameworkRules.ValidateSkill(content, complete: false);
        Name = content.Name;
        Description = content.Description;
        levels = content
            .Levels.Select((level, position) => SkillLevel.Create(this, level, position))
            .ToList();
    }

    internal void Publish()
    {
        if (IsPublished)
            throw new GrowthConflictException();
        FrameworkRules.ValidateSkill(this.ToDraft(), complete: true);
        IsPublished = true;
    }
}

internal sealed class SkillLevel
{
    public Guid OrganizationId { get; private set; }
    public Guid SkillId { get; private set; }
    public int Revision { get; private set; }
    public string Key { get; private set; } = "";
    public string Label { get; private set; } = "";
    public string Description { get; private set; } = "";
    public bool IncludesLowerLevels { get; private set; }
    public string LowerLevelExceptions { get; private set; } = "";
    public int Position { get; private set; }
    private List<SkillPoint> points = [];
    public IReadOnlyList<SkillPoint> Points => points.AsReadOnly();

    internal static SkillLevel Create(
        SkillRevisionRow revision,
        SkillLevelDraft content,
        int position
    )
    {
        var row = new SkillLevel
        {
            OrganizationId = revision.OrganizationId,
            SkillId = revision.SkillId,
            Revision = revision.Number,
            Key = content.Key,
            Label = content.Label,
            Description = content.Description,
            IncludesLowerLevels = content.IncludesLowerLevels,
            LowerLevelExceptions = content.LowerLevelExceptions,
            Position = position,
        };
        row.points = content
            .Points.Select((point, index) => SkillPoint.Create(row, point, index))
            .ToList();
        return row;
    }
}

internal sealed class SkillPoint
{
    public Guid OrganizationId { get; private set; }
    public Guid SkillId { get; private set; }
    public int Revision { get; private set; }
    public string LevelKey { get; private set; } = "";
    public string Key { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal? RequiredXp { get; private set; }
    public int Position { get; private set; }

    internal static SkillPoint Create(SkillLevel level, RubricPointDraft content, int position) =>
        new()
        {
            OrganizationId = level.OrganizationId,
            SkillId = level.SkillId,
            Revision = level.Revision,
            LevelKey = level.Key,
            Key = content.Key,
            Description = content.Description,
            RequiredXp = content.RequiredXp,
            Position = position,
        };
}

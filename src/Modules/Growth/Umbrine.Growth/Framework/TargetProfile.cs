using System.Security.Cryptography;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Framework;

internal sealed class TargetProfile
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public int? DraftNumber { get; private set; } = 1;
    public int? PublishedNumber { get; private set; }

    internal static TargetProfile Create(Guid organization, DateTimeOffset now) =>
        new()
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            Slug = "profile-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
        };

    internal void EnsureVersionMatches(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();
    }

    internal void Save(
        TargetProfileRevisionRow revision,
        TargetProfileDraft content,
        IReadOnlyDictionary<string, Guid> skills
    )
    {
        RequireDraft(revision);
        revision.Edit(content, skills);
        Version++;
    }

    internal void Publish(TargetProfileRevisionRow revision)
    {
        RequireDraft(revision);
        revision.Publish();
        PublishedNumber = revision.Number;
        DraftNumber = null;
        Version++;
    }

    internal TargetProfileRevisionRow Revise(TargetProfileRevisionRow published)
    {
        if (
            DraftNumber is not null
            || published.ProfileId != Id
            || published.OrganizationId != OrganizationId
            || published.Number != PublishedNumber
            || !published.IsPublished
        )
            throw new GrowthConflictException();
        DraftNumber = published.Number + 1;
        Version++;
        return TargetProfileRevisionRow.Create(
            this,
            DraftNumber.Value,
            published.ToDraft(),
            published.SourceText,
            published.Requirements.ToDictionary(x => x.SkillSlug, x => x.SkillId)
        );
    }

    private void RequireDraft(TargetProfileRevisionRow revision)
    {
        if (
            revision.OrganizationId != OrganizationId
            || revision.ProfileId != Id
            || revision.Number != DraftNumber
        )
            throw new GrowthConflictException();
    }
}

internal sealed class TargetProfileRevisionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid ProfileId { get; private set; }
    public int Number { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    /// <summary>Raw import provenance; server-only, never assigned by draft edits or returned by reads.</summary>
    public string SourceText { get; private set; } = "";
    public bool IsPublished { get; private set; }
    private List<TargetProfileRequirement> requirements = [];
    public IReadOnlyList<TargetProfileRequirement> Requirements => requirements.AsReadOnly();

    internal static TargetProfileRevisionRow Create(
        TargetProfile profile,
        int number,
        TargetProfileDraft content,
        string sourceText,
        IReadOnlyDictionary<string, Guid> skills
    )
    {
        var row = new TargetProfileRevisionRow
        {
            OrganizationId = profile.OrganizationId,
            ProfileId = profile.Id,
            Number = number,
            SourceText = sourceText,
        };
        row.Edit(content, skills);
        return row;
    }

    internal void Edit(TargetProfileDraft content, IReadOnlyDictionary<string, Guid> skills)
    {
        if (IsPublished)
            throw new GrowthConflictException();
        FrameworkRules.ValidateProfile(content, complete: false);
        Name = content.Name;
        Description = content.Description;
        requirements = content
            .Requirements.Select(
                (requirement, position) =>
                    TargetProfileRequirement.Create(
                        this,
                        requirement,
                        skills[requirement.SkillSlug],
                        position
                    )
            )
            .ToList();
    }

    internal void Publish()
    {
        if (IsPublished)
            throw new GrowthConflictException();
        FrameworkRules.ValidateProfile(this.ToDraft(), complete: true);
        IsPublished = true;
    }
}

internal sealed class TargetProfileRequirement
{
    public Guid OrganizationId { get; private set; }
    public Guid ProfileId { get; private set; }
    public int Revision { get; private set; }
    public Guid SkillId { get; private set; }
    public string SkillSlug { get; private set; } = "";
    public int SkillRevision { get; private set; }
    public string LevelKey { get; private set; } = "";
    public int Position { get; private set; }

    internal static TargetProfileRequirement Create(
        TargetProfileRevisionRow revision,
        ProfileRequirement content,
        Guid skill,
        int position
    ) =>
        new()
        {
            OrganizationId = revision.OrganizationId,
            ProfileId = revision.ProfileId,
            Revision = revision.Number,
            SkillId = skill,
            SkillSlug = content.SkillSlug,
            SkillRevision = content.Revision,
            LevelKey = content.LevelKey,
            Position = position,
        };
}

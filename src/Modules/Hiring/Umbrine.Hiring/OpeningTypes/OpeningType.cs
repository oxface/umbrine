using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.OpeningTypes;

internal sealed class OpeningType
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public int? DraftNumber { get; private set; } = 1;
    public int? PublishedNumber { get; private set; }

    internal static OpeningType Create(Guid organization, DateTimeOffset now) =>
        new()
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            Slug =
                "opening-type-"
                + Convert.ToHexStringLower(
                    System.Security.Cryptography.RandomNumberGenerator.GetBytes(8)
                ),
        };

    internal void EnsureVersionMatches(long expected)
    {
        if (Version != expected)
            throw new HiringConflictException();
    }

    internal void Save(OpeningTypeRevisionRow revision, OpeningTypeDraft content)
    {
        RequireDraft(revision);
        revision.Edit(content);
        Version++;
    }

    internal void Publish(
        OpeningTypeRevisionRow revision,
        IReadOnlyList<OpeningTypeCriterion> dependencies,
        DateTimeOffset now
    )
    {
        RequireDraft(revision);
        if (dependencies.Count != revision.Criteria.Count || dependencies.Any(x => !x.IsPublished))
            throw new HiringValidationException("hiring.opening-type.dependencies");
        revision.Publish(now);
        PublishedNumber = revision.Number;
        DraftNumber = null;
        Version++;
    }

    internal OpeningTypeRevisionRow Revise(OpeningTypeRevisionRow published)
    {
        if (
            published.OrganizationId != OrganizationId
            || published.OpeningTypeId != Id
            || DraftNumber is not null
            || published.Number != PublishedNumber
            || published.PublishedAt is null
        )
            throw new HiringConflictException();
        DraftNumber = published.Number + 1;
        Version++;
        return OpeningTypeRevisionRow.Create(this, DraftNumber.Value, published.ToDraft());
    }

    private void RequireDraft(OpeningTypeRevisionRow revision)
    {
        if (
            revision.OrganizationId != OrganizationId
            || revision.OpeningTypeId != Id
            || revision.Number != DraftNumber
        )
            throw new HiringConflictException();
    }
}

internal sealed class OpeningTypeRevisionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningTypeId { get; private set; }
    public int Number { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string BackgroundNotes { get; private set; } = "";
    public DateTimeOffset? PublishedAt { get; private set; }
    public List<OpeningTypeCriterionRow> Criteria { get; private set; } = [];

    internal static OpeningTypeRevisionRow Create(
        OpeningType type,
        int number,
        OpeningTypeDraft content
    )
    {
        var revision = new OpeningTypeRevisionRow
        {
            OrganizationId = type.OrganizationId,
            OpeningTypeId = type.Id,
            Number = number,
        };
        revision.Edit(content);
        return revision;
    }

    internal OpeningTypeDraft ToDraft() =>
        new(
            Name,
            Description,
            BackgroundNotes,
            Criteria
                .OrderBy(x => x.Position)
                .Select(x => new OpeningTypeCriterionReference(
                    x.CriterionSlug,
                    x.CriterionRevision
                ))
                .ToArray()
        );

    internal void Edit(OpeningTypeDraft content)
    {
        if (PublishedAt is not null)
            throw new HiringConflictException();
        Validate(content);
        Name = content.Name;
        Description = content.Description;
        BackgroundNotes = content.BackgroundNotes;
    }

    internal static void Validate(OpeningTypeDraft content)
    {
        if (
            content is null
            || content.Name is null
            || content.Description is null
            || content.BackgroundNotes is null
            || content.Criteria is null
            || content.Name.Length > 200
            || content.Description.Length > 8000
            || content.BackgroundNotes.Length > 16000
            || content.Criteria.Count > 100
        )
            throw new HiringValidationException("hiring.opening-type.invalid");
        if (
            content.Criteria.Any(x =>
                x is null
                || string.IsNullOrEmpty(x.CriterionSlug)
                || x.CriterionSlug.Length > 100
                || x.Revision < 1
            )
            || content
                .Criteria.Select(x => x.CriterionSlug)
                .Distinct(StringComparer.Ordinal)
                .Count() != content.Criteria.Count
        )
            throw new HiringValidationException("hiring.opening-type.references");
    }

    internal void Publish(DateTimeOffset now)
    {
        if (PublishedAt is not null)
            throw new HiringConflictException();
        if (
            string.IsNullOrWhiteSpace(Name)
            || string.IsNullOrWhiteSpace(Description)
            || Criteria.Count == 0
        )
            throw new HiringValidationException("hiring.opening-type.incomplete");
        PublishedAt = now;
    }
}

internal sealed class OpeningTypeCriterionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningTypeId { get; private set; }
    public int OpeningTypeRevision { get; private set; }
    public Guid CriterionId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public int CriterionRevision { get; private set; }
    public int Position { get; private set; }

    internal static OpeningTypeCriterionRow Create(
        OpeningTypeRevisionRow revision,
        Guid criterionId,
        OpeningTypeCriterionReference reference,
        int position
    ) =>
        new()
        {
            OrganizationId = revision.OrganizationId,
            OpeningTypeId = revision.OpeningTypeId,
            OpeningTypeRevision = revision.Number,
            CriterionId = criterionId,
            CriterionSlug = reference.CriterionSlug,
            CriterionRevision = reference.Revision,
            Position = position,
        };

    internal void Select(int revision, int position)
    {
        CriterionRevision = revision;
        Position = position;
    }
}

using System.Security.Cryptography;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria;

internal sealed class AssessmentCriterion
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public int? DraftNumber { get; private set; } = 1;
    public int? PublishedNumber { get; private set; }

    internal static AssessmentCriterion Create(Guid organization, DateTimeOffset now) =>
        new()
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            Slug = "criterion-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
        };

    internal void EnsureVersionMatches(long expected)
    {
        if (Version != expected)
            throw new HiringConflictException();
    }

    internal void Save(CriterionRevisionRow revision, CriterionDraft content, string context)
    {
        RequireDraft(revision);
        revision.Edit(content, context);
        Version++;
    }

    internal void Publish(CriterionRevisionRow revision)
    {
        RequireDraft(revision);
        revision.Publish();
        PublishedNumber = revision.Number;
        DraftNumber = null;
        Version++;
    }

    internal CriterionRevisionRow Revise(CriterionRevisionRow published, CriterionDraft content)
    {
        if (
            DraftNumber is not null
            || published.Number != PublishedNumber
            || !published.IsPublished
        )
            throw new HiringConflictException();
        DraftNumber = published.Number + 1;
        Version++;
        return CriterionRevisionRow.Create(this, DraftNumber.Value, content, published.Context);
    }

    private void RequireDraft(CriterionRevisionRow revision)
    {
        if (
            revision.OrganizationId != OrganizationId
            || revision.CriterionId != Id
            || revision.Number != DraftNumber
        )
            throw new HiringConflictException();
    }
}

internal sealed class CriterionRevisionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid CriterionId { get; private set; }
    public int Number { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    private List<CriterionRubricLevel> levels = [];
    public IReadOnlyList<CriterionRubricLevel> Levels => levels.AsReadOnly();
    public string Context { get; private set; } = "";
    public bool IsPublished { get; private set; }

    internal static CriterionRevisionRow Create(
        AssessmentCriterion criterion,
        int number,
        CriterionDraft content,
        string context
    )
    {
        var revision = new CriterionRevisionRow
        {
            OrganizationId = criterion.OrganizationId,
            CriterionId = criterion.Id,
            Number = number,
        };
        revision.Edit(content, context);
        return revision;
    }

    internal void Edit(CriterionDraft content, string context)
    {
        if (IsPublished)
            throw new HiringConflictException();
        CriterionContentPolicy.Validate(content, context, complete: false);
        Name = content.Name;
        Description = content.Description;
        levels = content
            .Levels.Select(
                (level, position) =>
                    CriterionRubricLevel.Create(
                        OrganizationId,
                        CriterionId,
                        Number,
                        level,
                        position
                    )
            )
            .ToList();

        Context = context;
    }

    internal void Publish()
    {
        if (IsPublished)
            throw new HiringConflictException();
        CriterionContentPolicy.ValidatePublished(this);
        IsPublished = true;
    }
}

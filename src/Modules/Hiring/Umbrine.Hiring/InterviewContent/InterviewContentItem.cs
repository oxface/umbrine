using System.Security.Cryptography;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

internal sealed class InterviewContentItem
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public bool IsArchived { get; private set; }
    public int? DraftNumber { get; private set; } = 1;
    public int? PublishedNumber { get; private set; }

    internal static InterviewContentItem Create(Guid organization, DateTimeOffset now) =>
        new()
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            Slug = "content-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
        };

    internal void Archive()
    {
        EnsureActive();
        IsArchived = true;
        Version++;
    }

    internal void Restore()
    {
        if (!IsArchived)
            throw new HiringConflictException();
        IsArchived = false;
        Version++;
    }

    internal void EnsureActive()
    {
        if (IsArchived)
            throw new HiringConflictException();
    }

    internal void EnsureVersionMatches(long expected)
    {
        if (Version != expected)
            throw new HiringConflictException();
    }

    internal void Save(
        InterviewContentRevisionRow revision,
        InterviewContentDraft content,
        string context
    )
    {
        RequireDraft(revision);
        revision.Edit(content, context);
        Version++;
    }

    internal void Publish(InterviewContentRevisionRow revision, DateTimeOffset now)
    {
        RequireDraft(revision);
        revision.Publish(now);
        PublishedNumber = revision.Number;
        DraftNumber = null;
        Version++;
    }

    internal InterviewContentRevisionRow Revise(
        InterviewContentRevisionRow published,
        InterviewContentDraft content
    )
    {
        EnsureActive();
        if (
            DraftNumber is not null
            || published.Number != PublishedNumber
            || !published.IsPublished
        )
            throw new HiringConflictException();
        DraftNumber = published.Number + 1;
        Version++;
        return InterviewContentRevisionRow.Create(
            this,
            DraftNumber.Value,
            content,
            published.Context
        );
    }

    private void RequireDraft(InterviewContentRevisionRow revision)
    {
        EnsureActive();
        if (
            revision.OrganizationId != OrganizationId
            || revision.ItemId != Id
            || revision.Number != DraftNumber
        )
            throw new HiringConflictException();
    }
}

internal sealed class InterviewContentRevisionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid ItemId { get; private set; }
    public int Number { get; private set; }
    public InterviewContentKind Kind { get; private set; } = InterviewContentKind.Question;
    public InterviewContentText Text { get; private set; } = new("", "", "", "", "", "");
    private List<ContentCriterion> criteria = [];
    public IReadOnlyList<ContentCriterion> Criteria => criteria.AsReadOnly();
    public string Context { get; private set; } = "";
    public bool IsPublished { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }

    internal static InterviewContentRevisionRow Create(
        InterviewContentItem item,
        int number,
        InterviewContentDraft content,
        string context
    )
    {
        var revision = new InterviewContentRevisionRow
        {
            OrganizationId = item.OrganizationId,
            ItemId = item.Id,
            Number = number,
        };
        revision.Edit(content, context);
        return revision;
    }

    internal void Edit(InterviewContentDraft content, string context)
    {
        if (IsPublished)
            throw new HiringConflictException();
        InterviewContentRules.ValidateDraft(content, context);
        Kind = content.Kind;
        Text = content.Text;
        criteria = content
            .Criteria.Select(
                (criterion, position) =>
                    ContentCriterion.Create(OrganizationId, ItemId, Number, criterion, position)
            )
            .ToList();

        Context = context;
    }

    internal void Publish(DateTimeOffset now)
    {
        if (IsPublished)
            throw new HiringConflictException();
        InterviewContentRules.ValidateText(Text, complete: true);
        if (criteria.Count == 0)
            throw new HiringValidationException("hiring.content.criteria-required");
        IsPublished = true;
        PublishedAt = now;
    }
}

using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

internal sealed class InterviewContentExclusionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? ItemId { get; private set; }
    public InterviewContentProposal Content { get; private set; } =
        new(new("", "", "", "", "", ""), []);
    public string Reason { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; }

    internal static InterviewContentExclusionRow Create(
        Guid organization,
        Guid owner,
        Guid? itemId,
        InterviewContentProposal content,
        string reason,
        DateTimeOffset now
    )
    {
        InterviewContentRules.ValidateText(content.Text, complete: false);
        InterviewContentRules.ValidateReferences(content.Criteria);
        if (reason is null || reason.Length > 8000)
            throw new HiringValidationException("hiring.content.invalid");
        return new()
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            OwnerId = owner,
            ItemId = itemId,
            Content = content,
            Reason = reason,
            CreatedAt = now,
        };
    }

    internal InterviewContentExclusion ToDetail() => new(Id, Content, Reason, CreatedAt);
}

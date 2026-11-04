using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

internal sealed class InterviewContentExclusionRow
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? ItemId { get; private set; }
    public InterviewContentText Text { get; private set; } = new("", "", "", "", "", "");
    private readonly List<ExcludedContentCriterion> criteria = [];
    public IReadOnlyList<ExcludedContentCriterion> Criteria => criteria.AsReadOnly();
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
        var exclusion = new InterviewContentExclusionRow
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            OwnerId = owner,
            ItemId = itemId,
            Text = content.Text,
            Reason = reason,
            CreatedAt = now,
        };
        exclusion.criteria.AddRange(
            content.Criteria.Select(
                (criterion, position) =>
                    ExcludedContentCriterion.Create(organization, exclusion.Id, criterion, position)
            )
        );
        return exclusion;
    }
}

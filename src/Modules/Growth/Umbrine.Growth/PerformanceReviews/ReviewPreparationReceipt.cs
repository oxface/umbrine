namespace Umbrine.Growth.PerformanceReviews;

internal sealed class ReviewPreparationReceipt(
    Guid organizationId,
    Guid recipientId,
    Guid personId,
    DateOnly targetOn
)
{
    public Guid OrganizationId { get; } = organizationId;
    public Guid RecipientId { get; } = recipientId;
    public Guid PersonId { get; } = personId;
    public DateOnly TargetOn { get; } = targetOn;
    public DateTimeOffset? ReadAt { get; private set; }
    public DateTimeOffset? EmailedAt { get; private set; }

    public Guid? EmailLeaseId { get; private set; }
    public DateTimeOffset? EmailLeaseUntil { get; private set; }

    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;

    public Guid? TryClaimEmail(DateTimeOffset now, TimeSpan leaseDuration)
    {
        if (EmailedAt != null || EmailLeaseUntil > now)
            return null;

        EmailLeaseId = Guid.NewGuid();
        EmailLeaseUntil = now + leaseDuration;
        return EmailLeaseId;
    }
}

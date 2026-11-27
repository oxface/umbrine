namespace Umbrine.Growth.PerformanceReviews;

internal sealed class ReviewNotificationReceipt(
    Guid organizationId,
    Guid recipientId,
    string kind,
    Guid subjectId,
    string occurrence
)
{
    public Guid OrganizationId { get; } = organizationId;
    public Guid RecipientId { get; } = recipientId;
    public string Kind { get; } = kind;
    public Guid SubjectId { get; } = subjectId;
    public string Occurrence { get; } = occurrence;
    public DateTimeOffset? PublishedAt { get; init; }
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

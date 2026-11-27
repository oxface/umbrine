using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed class LeaveNotificationReceipt(
    Guid organizationId,
    Guid recipientId,
    Guid absenceId,
    LeaveNotificationKind kind,
    long occurrence
)
{
    public Guid OrganizationId { get; } = organizationId;
    public Guid RecipientId { get; } = recipientId;
    public Guid AbsenceId { get; } = absenceId;
    public LeaveNotificationKind Kind { get; } = kind;
    public long Occurrence { get; } = occurrence;
    public DateTimeOffset? ReadAt { get; private set; }
    public DateTimeOffset? EmailedAt { get; private set; }
    public Guid? EmailLeaseId { get; private set; }
    public DateTimeOffset? EmailLeaseUntil { get; private set; }

    internal LeaveNotificationKey Key => new(Kind, AbsenceId, Occurrence);

    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;

    public Guid? TryClaimEmail(DateTimeOffset now)
    {
        if (EmailedAt != null || EmailLeaseUntil > now)
            return null;

        EmailLeaseId = Guid.NewGuid();
        EmailLeaseUntil = now.AddMinutes(1);
        return EmailLeaseId;
    }
}

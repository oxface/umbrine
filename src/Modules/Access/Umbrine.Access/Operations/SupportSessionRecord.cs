using Umbrine.Access.Contracts;

namespace Umbrine.Access.Operations;

internal sealed class SupportSessionRecord
{
    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public required string StaffIssuer { get; init; }
    public required string StaffSubject { get; init; }
    public required string OperatorName { get; init; }
    public required string Reason { get; init; }
    public DateTimeOffset RequestedAt { get; init; }
    public Guid? ApprovedBy { get; private set; }
    public Guid? EffectiveUserId { get; private set; }
    public Guid? ApproverReadmissionId { get; private set; }
    public Guid? EffectiveReadmissionId { get; private set; }
    public string? PageSlug { get; private set; }
    public long? PublishedVersion { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public long Version { get; private set; } = 1;

    internal SupportSessionStatus StatusAt(DateTimeOffset now)
    {
        if (RevokedAt.HasValue)
            return SupportSessionStatus.Revoked;

        if ((ExpiresAt ?? RequestedAt.AddDays(1)) <= now)
            return SupportSessionStatus.Expired;

        return ApprovedBy.HasValue ? SupportSessionStatus.Approved : SupportSessionStatus.Requested;
    }

    internal void Approve(
        ApproveSupportSession request,
        long publishedVersion,
        Guid approver,
        Guid? approverReadmissionId,
        Guid? effectiveReadmissionId,
        DateTimeOffset now
    )
    {
        if (Version != request.ExpectedVersion || StatusAt(now) != SupportSessionStatus.Requested)
            throw new OperatorWriteConflictException();

        if (request.DurationMinutes is not (15 or 30 or 60))
            throw new AccessValidationException("support.duration-invalid");

        ApprovedBy = approver;
        EffectiveUserId = request.EffectiveUserId;
        ApproverReadmissionId = approverReadmissionId;
        EffectiveReadmissionId = effectiveReadmissionId;
        PageSlug = request.PageSlug;
        PublishedVersion = publishedVersion;
        ExpiresAt = now.AddMinutes(request.DurationMinutes);
        Version++;
    }

    internal void Revoke(long expectedVersion, DateTimeOffset now)
    {
        if (
            Version != expectedVersion
            || StatusAt(now)
                is not (SupportSessionStatus.Requested or SupportSessionStatus.Approved)
        )
            throw new OperatorWriteConflictException();

        RevokedAt = now;
        Version++;
    }

    internal SupportSession Describe(DateTimeOffset now) =>
        new(
            Id,
            OperatorName,
            Reason,
            RequestedAt,
            StatusAt(now),
            EffectiveUserId,
            PageSlug,
            ApprovedBy,
            ExpiresAt,
            Version
        );
}

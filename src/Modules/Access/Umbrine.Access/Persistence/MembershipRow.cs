using Umbrine.Access.Contracts;

namespace Umbrine.Access.Persistence;

internal sealed class MembershipRow
{
    public Guid OrganizationId { get; init; }
    public Guid UserId { get; init; }
    public bool IsActive { get; private set; } = true;
    public bool CanAdminister { get; private set; }
    public bool CanManageBusinessGrants { get; private set; }
    public long Version { get; private set; } = 1;
    public DateTimeOffset? SuspensionAt { get; private set; }

    // Workflow activity before admission stays in-app only; readmission moves that boundary forward.
    public DateTimeOffset AdmittedAt { get; private init; }
    public DateTimeOffset? ReadmittedAt { get; private set; }

    // Identifies this admission occurrence. Delegated designations bind to it, so neither
    // readmission nor a Personnel relink to another account's membership inherits them.
    public Guid AdmissionId { get; private set; }

    internal static MembershipRow FoundingAdministrator(
        Guid organizationId,
        Guid userId,
        DateTimeOffset admittedAt
    ) =>
        new()
        {
            OrganizationId = organizationId,
            UserId = userId,
            AdmittedAt = admittedAt,
            AdmissionId = Guid.CreateVersion7(admittedAt),
            CanAdminister = true,
            CanManageBusinessGrants = true,
        };

    internal static MembershipRow InvitedMember(
        Guid organizationId,
        Guid userId,
        DateTimeOffset admittedAt
    ) =>
        new()
        {
            OrganizationId = organizationId,
            UserId = userId,
            AdmittedAt = admittedAt,
            AdmissionId = Guid.CreateVersion7(admittedAt),
        };

    internal bool IsActiveAt(DateTimeOffset now) =>
        IsActive && (SuspensionAt is null || SuspensionAt > now);

    internal bool Suspend(long expectedVersion, DateTimeOffset now)
    {
        RequireVersion(expectedVersion);
        if (!IsActiveAt(now))
            return false;

        IsActive = false;
        SuspensionAt = null;
        Version++;
        return true;
    }

    internal void ScheduleSuspension(
        long expectedVersion,
        DateTimeOffset cutoff,
        DateTimeOffset now
    )
    {
        RequireVersion(expectedVersion);
        if (!IsActive || SuspensionAt.HasValue)
            throw new AccessConflictException();
        if (cutoff <= now)
            throw new AccessValidationException("membership.suspension-in-future");

        SuspensionAt = cutoff;
        Version++;
    }

    internal DateTimeOffset CancelSuspension(long expectedVersion, DateTimeOffset now)
    {
        RequireVersion(expectedVersion);
        if (!IsActiveAt(now) || SuspensionAt is not { } cutoff)
            throw new AccessConflictException();

        SuspensionAt = null;
        Version++;
        return cutoff;
    }

    internal void Readmit(long expectedVersion, DateTimeOffset now)
    {
        RequireVersion(expectedVersion);
        if (IsActiveAt(now))
            throw new AccessConflictException();

        IsActive = true;
        SuspensionAt = null;
        ReadmittedAt = now;
        CanAdminister = false;
        CanManageBusinessGrants = false;
        Version++;
        AdmissionId = Guid.CreateVersion7(now);
    }

    internal bool ChangeTechnicalAdministration(
        ChangeMembershipAuthority request,
        DateTimeOffset now
    )
    {
        EnsureAuthorityCanChange(request.ExpectedVersion, now);
        if (CanAdminister == request.IsGranted)
            return false;

        CanAdminister = request.IsGranted;
        Version++;
        return true;
    }

    internal bool ChangeBusinessGrantAuthority(
        ChangeMembershipAuthority request,
        DateTimeOffset now
    )
    {
        EnsureAuthorityCanChange(request.ExpectedVersion, now);
        if (CanManageBusinessGrants == request.IsGranted)
            return false;

        CanManageBusinessGrants = request.IsGranted;
        Version++;
        return true;
    }

    private void EnsureAuthorityCanChange(long expectedVersion, DateTimeOffset now)
    {
        RequireVersion(expectedVersion);
        if (!IsActiveAt(now))
            throw new AccessValidationException("membership.authority-member-inactive");
    }

    private void RequireVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new AccessConflictException();
    }
}

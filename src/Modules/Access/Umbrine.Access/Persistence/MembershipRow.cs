using Umbrine.Access.Contracts;

namespace Umbrine.Access.Persistence;

internal sealed class MembershipRow
{
    public Guid OrganizationId { get; init; }
    public Guid UserId { get; init; }
    public bool IsActive { get; private set; } = true;
    public bool CanAdminister { get; init; }
    public bool CanManageBusinessGrants { get; init; }
    public long Version { get; private set; } = 1;
    public DateTimeOffset? SuspensionAt { get; private set; }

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

    private void RequireVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new AccessConflictException();
    }
}

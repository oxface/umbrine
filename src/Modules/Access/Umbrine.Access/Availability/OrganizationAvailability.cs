using Umbrine.Access.Contracts;

namespace Umbrine.Access.Availability;

internal sealed class OrganizationAvailability
{
    private OrganizationAvailability() { }

    public Guid OrganizationId { get; private init; }
    public bool IsActive { get; private set; } = true;
    public long Version { get; private set; }

    internal static OrganizationAvailability For(Guid organizationId) =>
        new() { OrganizationId = organizationId };

    internal OrganizationAvailabilityState State => new(IsActive, Version);

    internal bool Change(ChangeOrganizationAvailability change)
    {
        if (Version != change.ExpectedVersion)
            throw new OrganizationAvailabilityConflictException();

        if (string.IsNullOrWhiteSpace(change.Reason) || change.Reason.Trim().Length > 500)
            throw new AccessValidationException("organization.availability.reason-required");

        if (IsActive == change.IsActive)
            return false;

        IsActive = change.IsActive;
        Version++;
        return true;
    }
}

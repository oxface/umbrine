using System.Text.Json.Serialization;

namespace Umbrine.Access.Contracts;

// Stable wire discriminators, independent of CLR names. Each action owns its versioned payload.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(AccountRegisteredV1), "account.registered.v1")]
[JsonDerivedType(typeof(OrganizationCreatedV1), "organization.created.v1")]
[JsonDerivedType(typeof(OrganizationRenamedV1), "organization.renamed.v1")]
[JsonDerivedType(typeof(OrganizationSlugChangedV1), "organization.slug-changed.v1")]
[JsonDerivedType(
    typeof(OrganizationWorkingCalendarChangedV1),
    "organization.working-calendar-changed.v1"
)]
[JsonDerivedType(
    typeof(OrganizationWorkingCalendarChangedV2),
    "organization.working-calendar-changed.v2"
)]
[JsonDerivedType(typeof(OrganizationStructureChangedV1), "organization.structure-changed.v1")]
[JsonDerivedType(typeof(OrganizationStructureImportedV1), "organization.structure-imported.v1")]
[JsonDerivedType(typeof(OrganizationUnitLeadChangedV1), "organization.unit-lead-changed.v1")]
[JsonDerivedType(typeof(MembershipCreatedV1), "membership.created.v1")]
[JsonDerivedType(typeof(MembershipSuspendedV1), "membership.suspended.v1")]
[JsonDerivedType(typeof(MembershipReadmittedV1), "membership.readmitted.v1")]
[JsonDerivedType(
    typeof(TechnicalAdministrationChangedV1),
    "membership.technical-administration-changed.v1"
)]
[JsonDerivedType(
    typeof(BusinessGrantAuthorityChangedV1),
    "membership.business-grant-authority-changed.v1"
)]
[JsonDerivedType(typeof(MembershipSuspensionScheduledV1), "membership.suspension-scheduled.v1")]
[JsonDerivedType(typeof(MembershipSuspensionCancelledV1), "membership.suspension-cancelled.v1")]
[JsonDerivedType(typeof(InvitationCreatedV1), "invitation.created.v1")]
[JsonDerivedType(typeof(InvitationAcceptedV1), "invitation.accepted.v1")]
[JsonDerivedType(typeof(InvitationRevokedV1), "invitation.revoked.v1")]
[JsonDerivedType(typeof(BusinessPermissionChangedV1), "business-permission.changed.v1")]
[JsonDerivedType(typeof(BusinessRoleCreatedV1), "business-role.created.v1")]
[JsonDerivedType(typeof(BusinessRoleChangedV1), "business-role.changed.v1")]
[JsonDerivedType(typeof(BusinessRoleMemberChangedV1), "business-role.member-changed.v1")]
[JsonDerivedType(typeof(UnknownHistoryDetails), "unknown")]
public abstract record AccessHistoryDetails(long Version);

public sealed record AccountRegisteredV1(long Version) : AccessHistoryDetails(Version);

public sealed record OrganizationCreatedV1(long Version, string Name, string? Slug)
    : AccessHistoryDetails(Version);

public sealed record OrganizationRenamedV1(long Version, string Name)
    : AccessHistoryDetails(Version);

public sealed record OrganizationSlugChangedV1(long Version, string Slug, string PreviousSlug)
    : AccessHistoryDetails(Version);

public sealed record OrganizationWorkingCalendarChangedV1(
    long Version,
    string TimeZoneId,
    DayOfWeek[] WorkingDays,
    DateOnly[] Holidays
) : AccessHistoryDetails(Version);

public sealed record OrganizationWorkingCalendarChangedV2(
    long Version,
    string TimeZoneId,
    DayOfWeek[] WorkingDays,
    CalendarHoliday[] Holidays
) : AccessHistoryDetails(Version);

public sealed record OrganizationStructureChangedV1(
    long Version,
    StructureDefinition? Before,
    StructureDefinition After
) : AccessHistoryDetails(Version);

public sealed record OrganizationUnitLeadChangedV1(
    long Version,
    StructureDefinition Unit,
    UnitLeadAssignment? Before,
    UnitLeadAssignment After,
    UnitLeadAssignment? RelatedBefore,
    UnitLeadAssignment? RelatedAfter
) : AccessHistoryDetails(Version);

public sealed record MembershipCreatedV1(
    long Version,
    Guid MemberUserId,
    bool IsActive,
    bool CanAdminister,
    bool CanManageBusinessGrants
) : AccessHistoryDetails(Version);

public sealed record MembershipSuspensionScheduledV1(
    long Version,
    Guid MemberUserId,
    DateTimeOffset SuspensionAt,
    string TimeZoneId
) : AccessHistoryDetails(Version);

public sealed record MembershipSuspensionCancelledV1(
    long Version,
    Guid MemberUserId,
    DateTimeOffset SuspensionAt
) : AccessHistoryDetails(Version);

public sealed record MembershipSuspendedV1(
    long Version,
    Guid MemberUserId,
    bool IsActive,
    bool CanAdminister,
    bool CanManageBusinessGrants
) : AccessHistoryDetails(Version);

public sealed record TechnicalAdministrationChangedV1(
    long Version,
    Guid MemberUserId,
    bool IsGranted
) : AccessHistoryDetails(Version);

public sealed record BusinessGrantAuthorityChangedV1(
    long Version,
    Guid MemberUserId,
    bool IsGranted
) : AccessHistoryDetails(Version);

public sealed record MembershipReadmittedV1(
    long Version,
    Guid MemberUserId,
    string Reason,
    DateTimeOffset? PreviousScheduledCutoff,
    bool WithdrawnTechnicalAdministration,
    bool WithdrawnBusinessGrantAuthority
) : AccessHistoryDetails(Version);

public sealed record InvitationCreatedV1(long Version, Guid InvitationId, string RecipientEmail)
    : AccessHistoryDetails(Version);

public sealed record InvitationAcceptedV1(
    long Version,
    Guid InvitationId,
    string RecipientEmail,
    Guid MemberUserId
) : AccessHistoryDetails(Version);

public sealed record InvitationRevokedV1(long Version, Guid InvitationId, string RecipientEmail)
    : AccessHistoryDetails(Version);

public sealed record UnknownHistoryDetails() : AccessHistoryDetails(0);

public sealed record BusinessPermissionChangedV1(
    long Version,
    Guid MemberUserId,
    string Permission,
    bool IsGranted
) : AccessHistoryDetails(Version);

public sealed record BusinessRoleCreatedV1(
    long Version,
    Guid RoleId,
    string Name,
    string[] Permissions
) : AccessHistoryDetails(Version);

public sealed record BusinessRoleChangedV1(
    long Version,
    Guid RoleId,
    string Name,
    string[] Permissions,
    bool IsActive
) : AccessHistoryDetails(Version);

public sealed record BusinessRoleMemberChangedV1(
    long Version,
    Guid RoleId,
    string RoleName,
    Guid MemberUserId,
    bool IsAssigned
) : AccessHistoryDetails(Version);

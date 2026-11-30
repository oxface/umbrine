using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal static class AccessAudit
{
    internal static void Stage(
        AccessDbContext db,
        ActorContext actor,
        TimeProvider clock,
        Guid subject,
        Guid? organizationId,
        AccessHistoryDetails details
    )
    {
        var (action, subjectType) = details switch
        {
            BusinessRoleCreatedV1 => ("business-role.created", "business-role"),
            BusinessRoleChangedV1 => ("business-role.changed", "business-role"),
            BusinessRoleMemberChangedV1 => ("business-role.member-changed", "business-role"),
            BusinessPermissionChangedV1 => ("business-permission.changed", "business-grant"),
            AccountRegisteredV1 => ("account.registered", "account"),
            OrganizationCreatedV1 => ("organization.created", "organization"),
            OrganizationRenamedV1 => ("organization.renamed", "organization"),
            OrganizationWorkingCalendarChangedV2 => (
                "organization.working-calendar-changed",
                "organization"
            ),
            OrganizationStructureChangedV1 => (
                "organization.structure-changed",
                "organization-structure-definition"
            ),
            OrganizationStructureImportedV1 => (
                "organization.structure-imported",
                "organization-structure-definition"
            ),
            OrganizationUnitLeadChangedV1 => (
                "organization.unit-lead-changed",
                "organization-unit"
            ),
            OrganizationSlugChangedV1 => ("organization.slug-changed", "organization"),
            MembershipCreatedV1 => ("membership.created", "membership"),
            MembershipSuspendedV1 => ("membership.suspended", "membership"),
            MembershipReadmittedV1 => ("membership.readmitted", "membership"),
            TechnicalAdministrationChangedV1 => (
                "membership.technical-administration-changed",
                "membership"
            ),
            BusinessGrantAuthorityChangedV1 => (
                "membership.business-grant-authority-changed",
                "membership"
            ),
            MembershipSuspensionScheduledV1 => ("membership.suspension-scheduled", "membership"),
            MembershipSuspensionCancelledV1 => ("membership.suspension-cancelled", "membership"),
            InvitationCreatedV1 => ("invitation.created", "invitation"),
            InvitationAcceptedV1 => ("invitation.accepted", "invitation"),
            InvitationRevokedV1 => ("invitation.revoked", "invitation"),
            _ => throw new ArgumentException("Unsupported audit payload.", nameof(details)),
        };
        var now = clock.GetUtcNow();
        new EfAudit<AccessDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actor,
                "access",
                action,
                subjectType,
                subject.ToString("D"),
                "accepted",
                details is OrganizationWorkingCalendarChangedV2 ? 2 : 1,
                JsonSerializer.SerializeToElement(details, details.GetType()),
                tenantKey: organizationId?.ToString("D")
            )
        );
    }

    // Action + schema version select a whitelist. Existing immutable V1 records remain readable.
    internal static AccessHistoryDetails Read(AuditRecord record) =>
        (record.Action, record.SchemaVersion) switch
        {
            ("business-role.created", 1) => record.Details.Deserialize<BusinessRoleCreatedV1>()!,
            ("business-role.changed", 1) => record.Details.Deserialize<BusinessRoleChangedV1>()!,
            ("business-role.member-changed", 1) =>
                record.Details.Deserialize<BusinessRoleMemberChangedV1>()!,
            ("business-permission.changed", 1) =>
                record.Details.Deserialize<BusinessPermissionChangedV1>()!,
            ("account.registered", 1) => record.Details.Deserialize<AccountRegisteredV1>()!,
            ("organization.created", 1) => record.Details.Deserialize<OrganizationCreatedV1>()!,
            ("organization.renamed", 1) => record.Details.Deserialize<OrganizationRenamedV1>()!,
            ("organization.working-calendar-changed", 1) =>
                record.Details.Deserialize<OrganizationWorkingCalendarChangedV1>()!,
            ("organization.working-calendar-changed", 2) =>
                record.Details.Deserialize<OrganizationWorkingCalendarChangedV2>()!,
            ("organization.structure-changed", 1) =>
                record.Details.Deserialize<OrganizationStructureChangedV1>()!,
            ("organization.structure-imported", 1) =>
                record.Details.Deserialize<OrganizationStructureImportedV1>()!,
            ("organization.unit-lead-changed", 1) =>
                record.Details.Deserialize<OrganizationUnitLeadChangedV1>()!,
            ("organization.slug-changed", 1) =>
                record.Details.Deserialize<OrganizationSlugChangedV1>()!,
            ("membership.created", 1) => record.Details.Deserialize<MembershipCreatedV1>()!,
            ("membership.suspended", 1) => record.Details.Deserialize<MembershipSuspendedV1>()!,
            ("membership.readmitted", 1) => record.Details.Deserialize<MembershipReadmittedV1>()!,
            ("membership.technical-administration-changed", 1) =>
                record.Details.Deserialize<TechnicalAdministrationChangedV1>()!,
            ("membership.business-grant-authority-changed", 1) =>
                record.Details.Deserialize<BusinessGrantAuthorityChangedV1>()!,
            ("membership.suspension-scheduled", 1) =>
                record.Details.Deserialize<MembershipSuspensionScheduledV1>()!,
            ("membership.suspension-cancelled", 1) =>
                record.Details.Deserialize<MembershipSuspensionCancelledV1>()!,
            ("invitation.created", 1) => record.Details.Deserialize<InvitationCreatedV1>()!,
            ("invitation.accepted", 1) => record.Details.Deserialize<InvitationAcceptedV1>()!,
            ("invitation.revoked", 1) => record.Details.Deserialize<InvitationRevokedV1>()!,
            _ => new UnknownHistoryDetails(),
        };
}

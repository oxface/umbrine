import { formatDateTime, useLocale, useTranslation, type TFunction } from '@umbrine/i18n';
import { AuditHistory, type AuditEventPresentation } from '@umbrine/ui/components/audit-history';
import { permissionLabel } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import type { useOrganization } from './useOrganization';

type Entry = components['schemas']['OrganizationHistoryEntry'];
function event(
  entry: Entry,
  memberName: (id: string) => string,
  t: TFunction<'organization'>,
  locale: string,
): AuditEventPresentation {
  const titles: Record<string, string> = {
    'business-permission.changed.v1': t(
      ($) => $['organizationHistory.business-permission.changed.v1'],
    ),
    'organization.created.v1': t(($) => $['organizationHistory.organization.created.v1']),
    'organization.renamed.v1': t(($) => $['organizationHistory.organization.renamed.v1']),
    'organization.slug-changed.v1': t(($) => $['organizationHistory.organization.slug-changed.v1']),
    'organization.working-calendar-changed.v1': t(
      ($) => $['organizationHistory.organization.working-calendar-changed.v1'],
    ),
    'organization.working-calendar-changed.v2': t(
      ($) => $['organizationHistory.organization.working-calendar-changed.v1'],
    ),
    'invitation.created.v1': t(($) => $['organizationHistory.invitation.created.v1']),
    'invitation.accepted.v1': t(($) => $['organizationHistory.invitation.accepted.v1']),
    'invitation.revoked.v1': t(($) => $['organizationHistory.invitation.revoked.v1']),
    'membership.created.v1': t(($) => $['organizationHistory.membership.created.v1']),
    'membership.suspension-scheduled.v1': t(
      ($) => $['organizationHistory.membership.suspension-scheduled.v1'],
    ),
    'membership.suspension-cancelled.v1': t(
      ($) => $['organizationHistory.membership.suspension-cancelled.v1'],
    ),
    'membership.suspended.v1': t(($) => $['organizationHistory.membership.suspended.v1']),
    'membership.technical-administration-changed.v1': t(
      ($) => $['organizationHistory.membership.technical-administration-changed.v1'],
    ),
    'membership.business-grant-authority-changed.v1': t(
      ($) => $['organizationHistory.membership.business-grant-authority-changed.v1'],
    ),
    'membership.readmitted.v1': t(($) => $['organizationHistory.membership.readmitted.v1']),
  };
  const details = entry.details;
  const title =
    titles[details.kind ?? 'unknown'] ??
    t(($) => $['organizationHistory.unknown'], { action: entry.action });
  switch (details.kind) {
    case 'business-role.created.v1':
    case 'business-role.changed.v1':
      return {
        title: t(
          ($) =>
            $[
              details.kind === 'business-role.created.v1'
                ? 'roles.historyCreated'
                : 'roles.historyChanged'
            ],
        ),
        details: (
          <div className="space-y-1">
            <div>
              {details.name}
              {'isActive' in details && !details.isActive && ` · ${t(($) => $['roles.inactive'])}`}
            </div>
            <div className="text-sm text-muted-foreground">
              {details.permissions.map((key) => permissionLabel(key, locale)).join(', ') ||
                t(($) => $['roles.noPermissions'])}
            </div>
          </div>
        ),
      };
    case 'business-role.member-changed.v1':
      return {
        title: t(($) => $['roles.historyMemberChanged']),
        details: t(
          ($) => $[details.isAssigned ? 'roles.historyAssigned' : 'roles.historyRemoved'],
          { name: memberName(details.memberUserId), role: details.roleName },
        ),
      };
    case 'business-permission.changed.v1':
      return {
        title,
        details: details.isGranted
          ? t(($) => $['organizationHistory.granted'], {
              name: memberName(details.memberUserId),
              permission: permissionLabel(details.permission, locale),
            })
          : t(($) => $['organizationHistory.revoked'], {
              name: memberName(details.memberUserId),
              permission: permissionLabel(details.permission, locale),
            }),
      };
    case 'organization.created.v1':
    case 'organization.renamed.v1':
      return { title, details: details.name };
    case 'organization.slug-changed.v1':
      return {
        title,
        details: t(($) => $['organizationHistory.addressChanged'], {
          previous: details.previousSlug,
          current: details.slug,
        }),
      };
    case 'organization.structure-imported.v1':
      return {
        title: t(($) => $['structure.historyImported']),
        details: t(($) => $['structure.importSourceKey'], {
          name: details.after.name,
          sourceKey: details.sourceKey,
        }),
      };
    case 'organization.structure-changed.v1':
      return {
        title: t(
          ($) =>
            $[
              details.after.archivedAt
                ? 'structure.historyArchived'
                : details.before
                  ? 'structure.historyRevised'
                  : 'structure.historyCreated'
            ],
        ),
        details:
          details.before && details.before.name !== details.after.name
            ? t(($) => $['structure.historyRenamed'], {
                previous: details.before.name,
                current: details.after.name,
              })
            : details.after.name,
      };
    case 'organization.unit-lead-changed.v1':
      return {
        title: t(
          ($) =>
            $[
              details.after.cancelledAt
                ? 'structure.leadHistoryCancelled'
                : details.before
                  ? 'structure.leadHistoryEnded'
                  : 'structure.leadHistoryScheduled'
            ],
        ),
        details: t(($) => $['structure.leadHistoryDetails'], {
          unit: details.unit.name,
          name: details.after.personName,
        }),
      };
    case 'organization.working-calendar-changed.v1':
    case 'organization.working-calendar-changed.v2':
      return { title, details: details.timeZoneId };
    case 'invitation.created.v1':
    case 'invitation.accepted.v1':
    case 'invitation.revoked.v1':
      return { title, details: details.recipientEmail };
    case 'membership.technical-administration-changed.v1':
    case 'membership.business-grant-authority-changed.v1':
      return {
        title,
        details: t(
          ($) =>
            $[
              details.isGranted
                ? 'organizationHistory.authorityGranted'
                : 'organizationHistory.authorityRemoved'
            ],
          {
            name: memberName(details.memberUserId),
          },
        ),
      };
    case 'membership.readmitted.v1':
      return {
        title,
        details: t(($) => $['organizationHistory.membershipReadmissionDetails'], {
          name: memberName(details.memberUserId),
          reason: details.reason,
        }),
      };
    case 'membership.suspension-scheduled.v1':
    case 'membership.suspension-cancelled.v1':
      return {
        title,
        details: t(($) => $['organizationHistory.membershipCutoff'], {
          name: memberName(details.memberUserId),
          date: formatDateTime(
            details.suspensionAt,
            {
              timeZone:
                details.kind === 'membership.suspension-scheduled.v1' ? details.timeZoneId : 'UTC',
            },
            locale,
          ),
          zone: details.kind === 'membership.suspension-scheduled.v1' ? details.timeZoneId : 'UTC',
        }),
      };
    case 'membership.created.v1':
    case 'membership.suspended.v1':
      return { title, details: memberName(details.memberUserId) };
    default:
      return {
        title,
        details: t(($) => $['organizationHistory.detailsUnavailable'], {
          version: entry.schemaVersion,
        }),
      };
  }
}
export function OrganizationHistory({ state }: { state: ReturnType<typeof useOrganization> }) {
  const { t } = useTranslation('organization');
  const locale = useLocale();

  return (
    <AuditHistory
      title={t(($) => $['organizationHistory.organizationHistory'])}
      entries={state.history.data}
      pending={state.history.isPending}
      error={state.history.error}
      renderEvent={(entry) =>
        event(
          entry,
          (id) =>
            state.members.data?.find((member) => member.userId === id)?.displayName ??
            t(($) => $['organizationHistory.member'], { id }),
          t,
          locale,
        )
      }
      actorName={(id) => state.members.data?.find((member) => member.userId === id)?.displayName}
    />
  );
}

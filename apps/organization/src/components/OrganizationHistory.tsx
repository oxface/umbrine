import { useLocale, useTranslation, type TFunction } from '@umbrine/i18n';
import { AuditHistory, type AuditEventPresentation } from '@umbrine/ui/components/audit-history';
import { permissionLabel } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import type { useOrganization } from '../hooks/useOrganization';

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
    'invitation.created.v1': t(($) => $['organizationHistory.invitation.created.v1']),
    'invitation.accepted.v1': t(($) => $['organizationHistory.invitation.accepted.v1']),
    'invitation.revoked.v1': t(($) => $['organizationHistory.invitation.revoked.v1']),
    'membership.created.v1': t(($) => $['organizationHistory.membership.created.v1']),
    'membership.suspended.v1': t(($) => $['organizationHistory.membership.suspended.v1']),
  };
  const details = entry.details;
  const title =
    titles[details.kind ?? 'unknown'] ??
    t(($) => $['organizationHistory.unknown'], { action: entry.action });
  switch (details.kind) {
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
    case 'invitation.created.v1':
    case 'invitation.accepted.v1':
    case 'invitation.revoked.v1':
      return { title, details: details.recipientEmail };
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

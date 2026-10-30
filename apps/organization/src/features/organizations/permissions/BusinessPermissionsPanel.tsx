import { useTranslation } from '@umbrine/i18n';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { BusinessGrantsPanel } from './BusinessGrantsPanel';
import { BusinessRolesPanel } from './BusinessRolesPanel';

export function BusinessPermissionsPanel({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('organization');
  return (
    <RecordTabs
      label={t(($) => $['roles.sections'])}
      items={[
        {
          value: 'roles',
          label: t(($) => $['roles.title']),
          content: <BusinessRolesPanel organizationSlug={organizationSlug} />,
        },
        {
          value: 'direct',
          label: t(($) => $['roles.directGrants']),
          content: <BusinessGrantsPanel organizationSlug={organizationSlug} />,
        },
      ]}
    />
  );
}

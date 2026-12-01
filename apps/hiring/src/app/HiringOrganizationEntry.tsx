import { Navigate } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { hiringNavigationAccess, navigationDefinitions } from './navigation';

export function HiringOrganizationEntry({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const destinations = hiringNavigationAccess(permissions);
  const preferred = [
    'criteria',
    'candidates',
    'openings',
    'opening-types',
    'interview-content',
    'interviewers',
    'interviews',
  ] as const;
  const selected = preferred.find((id) => destinations[id]);
  const destination = navigationDefinitions.find((definition) => definition.id === selected);

  return (
    <QueryContent state={permissions} loading={t(($) => $['loadingOrganizations'])}>
      {() => destination && <Navigate to={destination.to} params={{ organizationSlug }} replace />}
    </QueryContent>
  );
}

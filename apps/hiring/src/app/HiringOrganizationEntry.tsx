import { Navigate } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { navigationDefinitions } from './navigation';

export function HiringOrganizationEntry({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const destinations: Record<(typeof navigationDefinitions)[number]['id'], boolean> = {
    criteria: permissions.canViewCriteria,
    candidates: permissions.canViewCandidates,
    openings: permissions.canViewOpenings,
    'opening-types': permissions.canViewTypes,
    'interview-content': permissions.canViewContent,
    interviewers: permissions.canViewInterviewers,
    interviews: true, // Active members can see their own and explicitly shared interviews.
    defaults: false,
    'interview-methods': false,
  };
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

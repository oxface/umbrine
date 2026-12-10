import { isWorkDate } from '@umbrine/time-reporting-work';
import { createFileRoute } from '@tanstack/react-router';
import { useCallback } from 'react';
import { OrganizationView } from '@/features/organizations/details/OrganizationView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug')({
  component: RouteComponent,
  validateSearch: coverageSearch,
});

function coverageSearch(search: Record<string, unknown>) {
  if (search.coverage === 'people')
    return {
      coverage: 'people' as const,
      period: search.period === 'Week' ? ('Week' as const) : ('Month' as const),
      date: typeof search.date === 'string' && isWorkDate(search.date) ? search.date : undefined,
    };

  return search.coverage === 'adjustments' ? { coverage: 'adjustments' as const } : {};
}

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  const search = Route.useSearch();
  const navigate = Route.useNavigate();
  const replaceOrganizationAddress = useCallback(
    (slug: string) => {
      void navigate({
        to: '/organizations/$organizationSlug',
        params: { organizationSlug: slug },
        search: coverageSearch(search),
        replace: true,
      });
    },
    [navigate, search],
  );

  return (
    <OrganizationView
      key={`${organizationSlug}:${search.coverage ?? ''}:${search.period ?? ''}:${search.date ?? ''}`}
      organizationSlug={organizationSlug}
      onCanonicalSlug={replaceOrganizationAddress}
      showAbsenceAdjustments={search.coverage === 'adjustments'}
      peopleCoverage={
        search.coverage === 'people' ? { period: search.period, date: search.date } : undefined
      }
    />
  );
}

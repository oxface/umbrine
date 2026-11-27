import { isWorkDate } from '@umbrine/time-reporting-work';
import { createFileRoute } from '@tanstack/react-router';
import { OrganizationView } from '@/features/organizations/details/OrganizationView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug')({
  component: RouteComponent,
  validateSearch: (search: Record<string, unknown>) =>
    search.coverage === 'people'
      ? {
          coverage: 'people' as const,
          period: search.period === 'Week' ? ('Week' as const) : ('Month' as const),
          date:
            typeof search.date === 'string' && isWorkDate(search.date) ? search.date : undefined,
        }
      : search.coverage === 'adjustments'
        ? { coverage: 'adjustments' as const }
        : {},
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  const search = Route.useSearch();
  return (
    <OrganizationView
      key={`${organizationSlug}:${search.coverage ?? ''}:${search.period ?? ''}:${search.date ?? ''}`}
      organizationSlug={organizationSlug}
      showAbsenceAdjustments={search.coverage === 'adjustments'}
      peopleCoverage={
        search.coverage === 'people' ? { period: search.period, date: search.date } : undefined
      }
    />
  );
}

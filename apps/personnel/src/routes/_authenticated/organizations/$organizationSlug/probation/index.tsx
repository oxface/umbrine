import { createFileRoute } from '@tanstack/react-router';
import { ProbationList } from '@/features/probation/ProbationList';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/probation/')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { person?: string; period?: string; start?: string } => ({
    person: typeof search.person === 'string' ? search.person : undefined,
    period: typeof search.period === 'string' ? search.period : undefined,
    start: typeof search.start === 'string' ? search.start : undefined,
  }),
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  const { person, period } = Route.useSearch();
  const handoff = person && period ? { personSlug: person, periodId: period } : undefined;
  return (
    <ProbationList
      key={`${organizationSlug}:${person ?? ''}:${period ?? ''}`}
      organizationSlug={organizationSlug}
      handoff={handoff}
    />
  );
}

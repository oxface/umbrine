import { createFileRoute } from '@tanstack/react-router';
import { CandidateView } from '@/features/candidates/CandidateView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/candidates/$candidateSlug/',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: 'sources' } =>
    search.tab === 'sources' ? { tab: 'sources' } : {},
  component: RouteComponent,
});
function RouteComponent() {
  const { organizationSlug, candidateSlug } = Route.useParams();
  const { tab } = Route.useSearch();
  return (
    <CandidateView
      key={organizationSlug + candidateSlug + (tab ?? 'profile')}
      organizationSlug={organizationSlug}
      candidateSlug={candidateSlug}
      initialTab={tab}
    />
  );
}

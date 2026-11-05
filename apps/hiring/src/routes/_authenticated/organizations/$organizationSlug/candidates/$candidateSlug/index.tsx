import { createFileRoute } from '@tanstack/react-router';
import { CandidateView } from '@/features/candidates/CandidateView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/candidates/$candidateSlug/',
)({ component: RouteComponent });
function RouteComponent() {
  const { organizationSlug, candidateSlug } = Route.useParams();
  return (
    <CandidateView
      key={organizationSlug + candidateSlug}
      organizationSlug={organizationSlug}
      candidateSlug={candidateSlug}
    />
  );
}

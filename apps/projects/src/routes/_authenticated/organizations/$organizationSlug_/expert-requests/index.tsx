import { createFileRoute } from '@tanstack/react-router';
import { ExpertRequestsView } from '@/features/experts/ExpertRequestsView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/expert-requests/',
)({
  component: ExpertRequests,
});

function ExpertRequests() {
  const { organizationSlug } = Route.useParams();
  return <ExpertRequestsView key={organizationSlug} organizationSlug={organizationSlug} />;
}

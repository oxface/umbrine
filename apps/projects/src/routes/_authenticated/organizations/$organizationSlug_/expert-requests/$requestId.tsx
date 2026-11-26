import { createFileRoute } from '@tanstack/react-router';
import { ExpertRequestView } from '@/features/experts/ExpertRequestView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/expert-requests/$requestId',
)({
  component: ExpertRequest,
});

function ExpertRequest() {
  const { organizationSlug, requestId } = Route.useParams();
  return (
    <ExpertRequestView
      key={`${organizationSlug}:${requestId}`}
      organizationSlug={organizationSlug}
      requestId={requestId}
    />
  );
}

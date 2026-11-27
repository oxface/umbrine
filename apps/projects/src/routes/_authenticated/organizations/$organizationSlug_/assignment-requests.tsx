import { createFileRoute } from '@tanstack/react-router';
import { AssignmentRequestsView } from '@/features/assignment-requests/AssignmentRequestsView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/assignment-requests',
)({
  component: AssignmentRequests,
});

function AssignmentRequests() {
  const { organizationSlug } = Route.useParams();
  return <AssignmentRequestsView key={organizationSlug} organizationSlug={organizationSlug} />;
}

import { createFileRoute } from '@tanstack/react-router';
import { AssignmentRequestsView } from '@/features/assignment-requests/AssignmentRequestsView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/assignment-requests',
)({
  validateSearch: (search: Record<string, unknown>) =>
    typeof search.request === 'string' ? { request: search.request } : {},
  component: AssignmentRequests,
});

function AssignmentRequests() {
  const { organizationSlug } = Route.useParams();
  const { request } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <AssignmentRequestsView
      key={organizationSlug}
      organizationSlug={organizationSlug}
      requestedId={request}
      onClearRequest={() => void navigate({ search: {}, replace: true, ignoreBlocker: true })}
    />
  );
}

import { createFileRoute } from '@tanstack/react-router';
import { CandidatesView } from '@/features/candidates/CandidatesView';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/candidates/')(
  { component: RouteComponent },
);
function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <CandidatesView key={organizationSlug} organizationSlug={organizationSlug} />;
}

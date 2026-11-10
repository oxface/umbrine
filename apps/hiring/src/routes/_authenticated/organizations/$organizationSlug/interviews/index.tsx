import { createFileRoute } from '@tanstack/react-router';
import { InterviewsList } from '@/features/interviews/InterviewsList';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/interviews/')(
  { component: RouteComponent },
);
function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <InterviewsList key={organizationSlug} organizationSlug={organizationSlug} />;
}

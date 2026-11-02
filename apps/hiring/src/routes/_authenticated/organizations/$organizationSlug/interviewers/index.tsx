import { createFileRoute } from '@tanstack/react-router';
import { InterviewerRegistryView } from '@/features/interviewers/InterviewerRegistryView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interviewers/',
)({ component: RouteComponent });
function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <InterviewerRegistryView key={organizationSlug} organizationSlug={organizationSlug} />;
}

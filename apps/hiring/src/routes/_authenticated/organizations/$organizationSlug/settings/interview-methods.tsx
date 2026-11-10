import { createFileRoute } from '@tanstack/react-router';
import { InterviewMethodsView } from '@/features/interview-methods/InterviewMethodsView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/settings/interview-methods',
)({ component: RouteComponent });

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <InterviewMethodsView key={organizationSlug} organizationSlug={organizationSlug} />;
}

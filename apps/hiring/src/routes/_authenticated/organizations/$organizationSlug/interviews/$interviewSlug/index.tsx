import { createFileRoute } from '@tanstack/react-router';
import { InterviewSessionView } from '@/features/interviews/InterviewSessionView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interviews/$interviewSlug/',
)({ staticData: { contentLayout: 'workspace' }, component: RouteComponent });
function RouteComponent() {
  const { organizationSlug, interviewSlug } = Route.useParams();
  return (
    <InterviewSessionView
      key={organizationSlug + interviewSlug}
      organizationSlug={organizationSlug}
      interviewSlug={interviewSlug}
    />
  );
}

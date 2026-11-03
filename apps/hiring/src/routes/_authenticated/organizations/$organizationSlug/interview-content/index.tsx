import { createFileRoute } from '@tanstack/react-router';
import { InterviewContentView } from '@/features/interview-content/library/InterviewContentView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interview-content/',
)({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return (
    <InterviewContentView key={[organizationSlug].join(':')} organizationSlug={organizationSlug} />
  );
}

import { createFileRoute } from '@tanstack/react-router';
import { InterviewAssessmentFormatView } from '@/features/interview-assessment-format/InterviewAssessmentFormatView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/settings/interview-assessment-format',
)({ component: RouteComponent });

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return (
    <InterviewAssessmentFormatView key={organizationSlug} organizationSlug={organizationSlug} />
  );
}

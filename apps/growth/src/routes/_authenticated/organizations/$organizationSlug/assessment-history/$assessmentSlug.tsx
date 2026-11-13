import { createFileRoute } from '@tanstack/react-router';
import { AssessmentDetailView } from '@/features/assessment-history/AssessmentDetailView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/assessment-history/$assessmentSlug',
)({ component: Page });
function Page() {
  const { organizationSlug, assessmentSlug } = Route.useParams();
  return (
    <AssessmentDetailView organizationSlug={organizationSlug} assessmentSlug={assessmentSlug} />
  );
}

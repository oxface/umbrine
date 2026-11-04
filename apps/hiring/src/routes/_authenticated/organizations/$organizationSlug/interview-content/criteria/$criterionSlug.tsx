import { createFileRoute } from '@tanstack/react-router';
import { CriterionInterviewContentView } from '@/features/interview-content/library/CriterionInterviewContentView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interview-content/criteria/$criterionSlug',
)({ component: View });
function View() {
  const { organizationSlug, criterionSlug } = Route.useParams();
  return (
    <CriterionInterviewContentView
      key={`${organizationSlug}:${criterionSlug}`}
      organizationSlug={organizationSlug}
      criterionSlug={criterionSlug}
    />
  );
}

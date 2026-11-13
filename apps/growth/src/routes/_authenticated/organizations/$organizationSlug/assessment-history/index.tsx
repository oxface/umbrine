import { createFileRoute } from '@tanstack/react-router';
import { AssessmentHistoryView } from '@/features/assessment-history/AssessmentHistoryView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/assessment-history/',
)({ component: Page });
function Page() {
  const { organizationSlug } = Route.useParams();
  return <AssessmentHistoryView organizationSlug={organizationSlug} />;
}

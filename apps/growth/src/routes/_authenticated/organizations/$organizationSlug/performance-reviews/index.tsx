import { createFileRoute } from '@tanstack/react-router';
import { PerformanceReviewList } from '@/features/performance-reviews/PerformanceReviewList';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/performance-reviews/',
)({ component: Page });
function Page() {
  const { organizationSlug } = Route.useParams();
  return <PerformanceReviewList organizationSlug={organizationSlug} />;
}

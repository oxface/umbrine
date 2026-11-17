import { createFileRoute } from '@tanstack/react-router';
import { PerformanceReviewView } from '@/features/performance-reviews/PerformanceReviewView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/performance-reviews/$reviewId',
)({ component: Page });
function Page() {
  const { organizationSlug, reviewId } = Route.useParams();
  return <PerformanceReviewView organizationSlug={organizationSlug} reviewId={reviewId} />;
}

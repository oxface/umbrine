import { createFileRoute } from '@tanstack/react-router';
import { MyReviewRequests } from '@/features/performance-review-requests/MyReviewRequests';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/performance-reviews',
)({ component: PerformanceReviewsPage });

function PerformanceReviewsPage() {
  const { organizationSlug } = Route.useParams();
  return <MyReviewRequests key={organizationSlug} organizationSlug={organizationSlug} />;
}

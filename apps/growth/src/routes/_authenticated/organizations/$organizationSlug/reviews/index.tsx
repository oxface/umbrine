import { createFileRoute } from '@tanstack/react-router';
import { MyReviewsView } from '@/features/objective-reviews/MyReviewsView';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/reviews/')({
  component: Page,
});
function Page() {
  const { organizationSlug } = Route.useParams();
  return <MyReviewsView organizationSlug={organizationSlug} />;
}

import { createFileRoute } from '@tanstack/react-router';
import { MyReviewsView } from '@/features/objective-reviews/MyReviewsView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/reviews')({
  validateSearch: (search: Record<string, unknown>): { objective?: string } => ({
    objective: typeof search.objective === 'string' ? search.objective : undefined,
  }),
  component: RouteComponent,
});
function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  const { objective } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <MyReviewsView
      organizationSlug={organizationSlug}
      objectiveSlug={objective}
      onSelect={(objective) => {
        void navigate({ search: { objective } });
      }}
    />
  );
}

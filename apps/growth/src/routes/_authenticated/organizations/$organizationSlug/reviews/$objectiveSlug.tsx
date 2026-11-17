import { createFileRoute } from '@tanstack/react-router';
import { AssignedObjectiveView } from '@/features/objective-reviews/AssignedObjectiveView';
import { OwnObjectiveView } from '@/features/objective-reviews/OwnObjectiveView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/reviews/$objectiveSlug',
)({
  validateSearch: (search: Record<string, unknown>): { own?: boolean } => ({
    own: search.own === true || search.own === 'true' || undefined,
  }),
  component: Page,
});
function Page() {
  const params = Route.useParams();
  const { own } = Route.useSearch();
  return own ? (
    <OwnObjectiveView key={JSON.stringify(params)} {...params} />
  ) : (
    <AssignedObjectiveView key={JSON.stringify(params)} {...params} />
  );
}

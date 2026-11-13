import { createFileRoute } from '@tanstack/react-router';
import { ObjectiveView } from '@/features/roadmap/ObjectiveView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/roadmap/objectives/$objectiveSlug',
)({ component: RouteComponent });
function RouteComponent() {
  const { organizationSlug, objectiveSlug } = Route.useParams();
  return <ObjectiveView organizationSlug={organizationSlug} objectiveSlug={objectiveSlug} />;
}

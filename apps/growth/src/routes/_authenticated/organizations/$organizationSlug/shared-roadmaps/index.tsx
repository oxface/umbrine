import { createFileRoute } from '@tanstack/react-router';
import { SharedRoadmapsView } from '@/features/mentoring/SharedRoadmapsView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/shared-roadmaps/',
)({ component: RouteComponent });
function RouteComponent() {
  return <SharedRoadmapsView organizationSlug={Route.useParams().organizationSlug} />;
}

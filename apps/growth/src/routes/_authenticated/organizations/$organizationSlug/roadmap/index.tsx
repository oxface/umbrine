import { createFileRoute } from '@tanstack/react-router';
import { RoadmapView } from '@/features/roadmap/RoadmapView';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/roadmap/')({
  validateSearch: (search: Record<string, unknown>): { objective?: string } => ({
    objective: typeof search.objective === 'string' ? search.objective : undefined,
  }),
  component: RouteComponent,
});
function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  const { objective } = Route.useSearch();
  return <RoadmapView organizationSlug={organizationSlug} objectiveSlug={objective} />;
}

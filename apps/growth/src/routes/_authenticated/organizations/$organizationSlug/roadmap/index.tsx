import { createFileRoute } from '@tanstack/react-router';
import { RoadmapView } from '@/features/roadmap/RoadmapView';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/roadmap/')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { objective?: string; tab?: string; roadmap?: string; view?: 'history' } => ({
    roadmap: typeof search.roadmap === 'string' ? search.roadmap : undefined,
    view: search.view === 'history' ? 'history' : undefined,
    objective: typeof search.objective === 'string' ? search.objective : undefined,
    tab: ['overview', 'objectives', 'baseline', 'plan', 'participants', 'history'].includes(
      String(search.tab),
    )
      ? String(search.tab)
      : undefined,
  }),
  component: RouteComponent,
});
function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  const { objective, tab, roadmap, view } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <RoadmapView
      organizationSlug={organizationSlug}
      objectiveSlug={objective}
      roadmapId={roadmap}
      showHistory={view === 'history'}
      sections={{
        value: tab ?? (objective ? 'objectives' : 'overview'),
        onValueChange: (tab) => {
          void navigate({
            ignoreBlocker: true,
            search: (previous) => ({
              ...previous,
              tab,
            }),
          });
        },
      }}
    />
  );
}

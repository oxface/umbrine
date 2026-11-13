import { createFileRoute } from '@tanstack/react-router';
import { SharedRoadmapView } from '@/features/mentoring/SharedRoadmapView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/shared-roadmaps/$personSlug',
)({
  validateSearch: (search: Record<string, unknown>): { objective?: string; tab?: string } => ({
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
  const { organizationSlug, personSlug } = Route.useParams();
  const { objective, tab } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <SharedRoadmapView
      key={`${organizationSlug}:${personSlug}`}
      organizationSlug={organizationSlug}
      personSlug={personSlug}
      objectiveSlug={objective}
      sections={{
        value: tab ?? (objective ? 'objectives' : 'overview'),
        onValueChange: (tab) => {
          void navigate({ search: (previous) => ({ ...previous, tab }) });
        },
      }}
    />
  );
}

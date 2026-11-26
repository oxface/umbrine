import { createFileRoute } from '@tanstack/react-router';
import { ProjectView } from '@/features/projects/ProjectView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/projects/$projectId',
)({
  validateSearch: (
    search: Record<string, unknown>,
  ): { tab?: 'time-reporting' | 'assignments' | 'teams' } => ({
    tab:
      search.tab === 'time-reporting' || search.tab === 'assignments' || search.tab === 'teams'
        ? search.tab
        : undefined,
  }),
  component: Project,
});

function Project() {
  const { organizationSlug, projectId } = Route.useParams();
  const { tab } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <ProjectView
      key={`${organizationSlug}:${projectId}`}
      organizationSlug={organizationSlug}
      projectId={projectId}
      sections={{
        value: tab ?? 'general',
        onValueChange: (value) => {
          const tab =
            value === 'time-reporting' || value === 'assignments' || value === 'teams'
              ? value
              : undefined;
          void navigate({ ignoreBlocker: true, search: (previous) => ({ ...previous, tab }) });
        },
      }}
    />
  );
}

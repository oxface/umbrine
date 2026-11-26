import { createFileRoute } from '@tanstack/react-router';
import { TeamView } from '@/features/teams/TeamView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/teams/$teamId',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: 'projects' } => ({
    tab: search.tab === 'projects' ? search.tab : undefined,
  }),
  component: Team,
});

function Team() {
  const { organizationSlug, teamId } = Route.useParams();
  const { tab } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <TeamView
      key={`${organizationSlug}:${teamId}`}
      organizationSlug={organizationSlug}
      teamId={teamId}
      sections={{
        value: tab ?? 'members',
        onValueChange: (value) => {
          void navigate({
            ignoreBlocker: true,
            search: { tab: value === 'projects' ? value : undefined },
          });
        },
      }}
    />
  );
}

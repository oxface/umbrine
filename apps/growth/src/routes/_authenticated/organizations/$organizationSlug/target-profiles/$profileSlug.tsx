import { createFileRoute } from '@tanstack/react-router';
import { ProfileView } from '@/features/framework/ProfileView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/target-profiles/$profileSlug',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: string } => ({
    tab: ['definition', 'history', 'revisions'].includes(String(search.tab))
      ? String(search.tab)
      : undefined,
  }),
  component: Page,
});
function Page() {
  const params = Route.useParams();
  const { tab } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <ProfileView
      key={JSON.stringify(params)}
      {...params}
      sections={{
        value: tab ?? 'definition',
        onValueChange: (tab) => {
          void navigate({ ignoreBlocker: true, search: (previous) => ({ ...previous, tab }) });
        },
      }}
    />
  );
}

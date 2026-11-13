import { createFileRoute } from '@tanstack/react-router';
import { SkillView } from '@/features/framework/SkillView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/skills/$skillSlug',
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
    <SkillView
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

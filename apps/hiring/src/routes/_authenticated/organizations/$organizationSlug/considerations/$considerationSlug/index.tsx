import { createFileRoute } from '@tanstack/react-router';
import { ConsiderationView } from '@/features/considerations/ConsiderationView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/considerations/$considerationSlug/',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: string } => ({
    tab: ['context', 'brief', 'preparation', 'interviews', 'history'].includes(String(search.tab))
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
    <ConsiderationView
      key={JSON.stringify(params)}
      {...params}
      sections={{
        value: tab ?? 'context',
        onValueChange: (tab) => {
          void navigate({ ignoreBlocker: true, search: (previous) => ({ ...previous, tab }) });
        },
      }}
    />
  );
}

import { createFileRoute } from '@tanstack/react-router';
import { ConsiderationView } from '@/features/considerations/ConsiderationView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/considerations/$considerationSlug/',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: string; from?: 'opening' } => ({
    from: search.from === 'opening' ? 'opening' : undefined,
    tab: ['context', 'brief', 'preparation', 'interviews', 'pipeline', 'history'].includes(
      String(search.tab),
    )
      ? String(search.tab)
      : undefined,
  }),
  component: Page,
});
function Page() {
  const params = Route.useParams();
  const { tab, from } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <ConsiderationView
      key={JSON.stringify(params)}
      {...params}
      fromOpening={from === 'opening'}
      sections={{
        value: tab ?? 'context',
        onValueChange: (tab) => {
          void navigate({ ignoreBlocker: true, search: (previous) => ({ ...previous, tab }) });
        },
      }}
    />
  );
}

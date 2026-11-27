import { createFileRoute } from '@tanstack/react-router';
import { AllowanceView } from '@/features/allowances/AllowanceView';
export const Route = createFileRoute('/_authenticated/organizations/$slug')({
  validateSearch: (search: Record<string, unknown>): { tab?: string } => ({
    tab:
      typeof search.tab === 'string' &&
      ['history', 'availability', 'capabilities', 'inference-runs', 'support'].includes(search.tab)
        ? search.tab
        : undefined,
  }),
  component: Page,
});
function Page() {
  const params = Route.useParams();
  const { tab } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <AllowanceView
      key={JSON.stringify(params)}
      {...params}
      sections={{
        value: tab ?? 'overview',
        onValueChange: (tab) => {
          void navigate({ ignoreBlocker: true, search: { tab } });
        },
      }}
    />
  );
}

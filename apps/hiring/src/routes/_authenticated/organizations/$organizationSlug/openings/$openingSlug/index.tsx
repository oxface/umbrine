import { createFileRoute } from '@tanstack/react-router';
import { OpeningView } from '@/features/openings/editor/OpeningView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/openings/$openingSlug/',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: string } => ({
    tab: [
      'definition',
      'preparation',
      'interviewers',
      'blueprint',
      'workflow',
      'candidates',
      'history',
    ].includes(String(search.tab))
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
    <OpeningView
      key={JSON.stringify(params)}
      {...params}
      sections={{
        value: tab ?? 'workflow',
        onValueChange: (tab) => {
          void navigate({ ignoreBlocker: true, search: (previous) => ({ ...previous, tab }) });
        },
      }}
    />
  );
}

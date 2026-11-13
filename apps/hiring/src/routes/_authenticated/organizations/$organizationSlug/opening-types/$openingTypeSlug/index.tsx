import { createFileRoute } from '@tanstack/react-router';
import { OpeningTypeView } from '@/features/opening-types/editor/OpeningTypeView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/opening-types/$openingTypeSlug/',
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
    <OpeningTypeView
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

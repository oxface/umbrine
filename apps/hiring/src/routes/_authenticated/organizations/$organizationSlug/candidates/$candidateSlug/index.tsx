import { createFileRoute } from '@tanstack/react-router';
import { CandidateView } from '@/features/candidates/CandidateView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/candidates/$candidateSlug/',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: string } => ({
    tab: ['profile', 'sources', 'openings', 'history'].includes(String(search.tab))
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
    <CandidateView
      key={JSON.stringify(params)}
      {...params}
      sections={{
        value: tab ?? 'profile',
        onValueChange: (tab) => {
          void navigate({ ignoreBlocker: true, search: (previous) => ({ ...previous, tab }) });
        },
      }}
    />
  );
}

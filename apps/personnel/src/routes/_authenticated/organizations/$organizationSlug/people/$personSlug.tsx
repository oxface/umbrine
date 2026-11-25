import { createFileRoute } from '@tanstack/react-router';
import { PersonView } from '@/features/people/editor/PersonView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/people/$personSlug',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: string } => ({
    tab: [
      'profile',
      'account',
      'responsible-hr',
      'history',
      'skill-levels',
      'job-profiles',
      'affiliations',
      'managers',
      'onboarding',
      'employment',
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
    <PersonView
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

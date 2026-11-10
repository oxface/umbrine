import { createFileRoute } from '@tanstack/react-router';
import { ConsiderationView } from '@/features/considerations/ConsiderationView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/considerations/$considerationSlug/',
)({
  validateSearch: (
    search: Record<string, unknown>,
  ): { tab?: 'preparation' | 'brief' | 'interviews' } => ({
    tab:
      search.tab === 'preparation' || search.tab === 'brief' || search.tab === 'interviews'
        ? search.tab
        : undefined,
  }),
  component: RouteComponent,
});
function RouteComponent() {
  const { organizationSlug, considerationSlug } = Route.useParams();
  const { tab } = Route.useSearch();
  return (
    <ConsiderationView
      key={organizationSlug + considerationSlug + tab}
      organizationSlug={organizationSlug}
      considerationSlug={considerationSlug}
      initialTab={tab}
    />
  );
}

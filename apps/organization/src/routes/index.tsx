import { createFileRoute } from '@tanstack/react-router';
import { OrganizationsView } from '@/features/organizations/directory/OrganizationsView';

export const Route = createFileRoute('/')({
  validateSearch: (search: Record<string, unknown>): { manage?: boolean } => ({
    manage: search.manage === true || search.manage === 'true' ? true : undefined,
  }),
  component: RouteComponent,
});

function RouteComponent() {
  const { manage } = Route.useSearch();
  return <OrganizationsView manage={manage} />;
}

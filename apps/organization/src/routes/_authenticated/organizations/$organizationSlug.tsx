import { createFileRoute } from '@tanstack/react-router';
import { OrganizationView } from '@/features/organizations/details/OrganizationView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug')({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return (
    <OrganizationView key={[organizationSlug].join(':')} organizationSlug={organizationSlug} />
  );
}

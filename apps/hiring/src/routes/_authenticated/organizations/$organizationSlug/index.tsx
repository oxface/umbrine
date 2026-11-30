import { createFileRoute } from '@tanstack/react-router';
import { HiringOrganizationEntry } from '@/app/HiringOrganizationEntry';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/')({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <HiringOrganizationEntry organizationSlug={organizationSlug} />;
}

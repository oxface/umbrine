import { createFileRoute } from '@tanstack/react-router';
import { CriteriaView } from '@/features/criteria/library/CriteriaView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/criteria/')({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <CriteriaView key={[organizationSlug].join(':')} organizationSlug={organizationSlug} />;
}

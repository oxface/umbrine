import { createFileRoute } from '@tanstack/react-router';
import { PeopleView } from '@/features/people/library/PeopleView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/people/')({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <PeopleView key={[organizationSlug].join(':')} organizationSlug={organizationSlug} />;
}

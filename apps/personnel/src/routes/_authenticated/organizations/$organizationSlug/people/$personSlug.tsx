import { createFileRoute } from '@tanstack/react-router';
import { PersonView } from '@/features/people/editor/PersonView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/people/$personSlug',
)({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug, personSlug } = Route.useParams();
  return (
    <PersonView
      key={[organizationSlug, personSlug].join(':')}
      organizationSlug={organizationSlug}
      personSlug={personSlug}
    />
  );
}

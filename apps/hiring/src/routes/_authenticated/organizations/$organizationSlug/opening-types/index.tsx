import { createFileRoute } from '@tanstack/react-router';
import { OpeningTypesView } from '@/features/opening-types/library/OpeningTypesView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/opening-types/',
)({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return (
    <OpeningTypesView key={[organizationSlug].join(':')} organizationSlug={organizationSlug} />
  );
}

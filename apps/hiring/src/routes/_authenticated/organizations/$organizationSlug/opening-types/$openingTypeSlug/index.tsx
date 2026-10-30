import { createFileRoute } from '@tanstack/react-router';
import { OpeningTypeView } from '@/features/opening-types/editor/OpeningTypeView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/opening-types/$openingTypeSlug/',
)({ component: RouteComponent });

function RouteComponent() {
  const { organizationSlug, openingTypeSlug } = Route.useParams();
  return (
    <OpeningTypeView
      key={[organizationSlug, openingTypeSlug].join(':')}
      organizationSlug={organizationSlug}
      openingTypeSlug={openingTypeSlug}
    />
  );
}

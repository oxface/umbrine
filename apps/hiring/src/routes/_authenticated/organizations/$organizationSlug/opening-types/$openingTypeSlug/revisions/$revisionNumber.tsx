import { createFileRoute } from '@tanstack/react-router';
import { OpeningTypeRevisionView } from '@/features/opening-types/revisions/OpeningTypeRevisionView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/opening-types/$openingTypeSlug/revisions/$revisionNumber',
)({ component: RouteComponent });

function RouteComponent() {
  const { organizationSlug, openingTypeSlug, revisionNumber } = Route.useParams();
  return (
    <OpeningTypeRevisionView
      key={[organizationSlug, openingTypeSlug, revisionNumber].join(':')}
      organizationSlug={organizationSlug}
      openingTypeSlug={openingTypeSlug}
      revisionNumber={revisionNumber}
    />
  );
}

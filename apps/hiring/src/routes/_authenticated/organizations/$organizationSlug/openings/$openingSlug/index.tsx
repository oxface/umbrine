import { createFileRoute } from '@tanstack/react-router';
import { OpeningView } from '@/features/openings/editor/OpeningView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/openings/$openingSlug/',
)({ component: RouteComponent });
function RouteComponent() {
  const { organizationSlug, openingSlug } = Route.useParams();
  return (
    <OpeningView
      key={`${organizationSlug}:${openingSlug}`}
      organizationSlug={organizationSlug}
      openingSlug={openingSlug}
    />
  );
}

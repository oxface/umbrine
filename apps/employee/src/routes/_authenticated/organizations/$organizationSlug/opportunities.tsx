import { createFileRoute } from '@tanstack/react-router';
import { OpportunitiesView } from '@/features/opportunities/OpportunitiesView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/opportunities',
)({
  component: OpportunitiesRoute,
});

function OpportunitiesRoute() {
  const { organizationSlug } = Route.useParams();
  return <OpportunitiesView key={organizationSlug} organizationSlug={organizationSlug} />;
}

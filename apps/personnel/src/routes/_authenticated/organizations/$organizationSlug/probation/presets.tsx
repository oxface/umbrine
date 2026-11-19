import { createFileRoute } from '@tanstack/react-router';
import { ProbationPresets } from '@/features/probation/ProbationPresets';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/probation/presets',
)({ component: RouteComponent });

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <ProbationPresets key={organizationSlug} organizationSlug={organizationSlug} />;
}

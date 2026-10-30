import { createFileRoute } from '@tanstack/react-router';
import { CriterionDefaultsView } from '@/features/criteria/defaults/CriterionDefaultsView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/settings/criteria',
)({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return (
    <CriterionDefaultsView key={[organizationSlug].join(':')} organizationSlug={organizationSlug} />
  );
}

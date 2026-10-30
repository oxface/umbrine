import { createFileRoute } from '@tanstack/react-router';
import { CriterionView } from '@/features/criteria/editor/CriterionView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/criteria/$criterionSlug/',
)({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug, criterionSlug } = Route.useParams();
  return (
    <CriterionView
      key={[organizationSlug, criterionSlug].join(':')}
      organizationSlug={organizationSlug}
      criterionSlug={criterionSlug}
    />
  );
}

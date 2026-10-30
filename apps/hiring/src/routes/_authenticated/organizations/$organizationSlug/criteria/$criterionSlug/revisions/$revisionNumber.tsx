import { createFileRoute } from '@tanstack/react-router';
import { CriterionRevisionView } from '@/features/criteria/revisions/CriterionRevisionView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber',
)({ component: RouteComponent });

function RouteComponent() {
  const { organizationSlug, criterionSlug, revisionNumber } = Route.useParams();
  return (
    <CriterionRevisionView
      key={[organizationSlug, criterionSlug, revisionNumber].join(':')}
      organizationSlug={organizationSlug}
      criterionSlug={criterionSlug}
      revisionNumber={revisionNumber}
    />
  );
}

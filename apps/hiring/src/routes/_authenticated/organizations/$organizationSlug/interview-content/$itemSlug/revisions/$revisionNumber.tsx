import { createFileRoute } from '@tanstack/react-router';
import { InterviewContentRevisionView } from '@/features/interview-content/revisions/InterviewContentRevisionView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interview-content/$itemSlug/revisions/$revisionNumber',
)({ component: RouteComponent });

function RouteComponent() {
  const { organizationSlug, itemSlug, revisionNumber } = Route.useParams();
  const { fromCriterion } = Route.useSearch();
  return (
    <InterviewContentRevisionView
      key={[organizationSlug, itemSlug, revisionNumber].join(':')}
      organizationSlug={organizationSlug}
      itemSlug={itemSlug}
      fromCriterion={fromCriterion}
      revisionNumber={revisionNumber}
    />
  );
}

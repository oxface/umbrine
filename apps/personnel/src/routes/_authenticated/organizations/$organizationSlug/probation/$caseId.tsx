import { createFileRoute } from '@tanstack/react-router';
import { ProbationCaseView } from '@/features/probation/ProbationCaseView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/probation/$caseId',
)({ component: RouteComponent });

function RouteComponent() {
  const { organizationSlug, caseId } = Route.useParams();
  return (
    <ProbationCaseView
      key={`${organizationSlug}:${caseId}`}
      organizationSlug={organizationSlug}
      caseId={caseId}
    />
  );
}

import { createFileRoute } from '@tanstack/react-router';
import { InterviewReportView } from '@/features/interviews/reports/InterviewReportView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interviews/$interviewSlug/report',
)({ component: RouteComponent });
function RouteComponent() {
  const { organizationSlug, interviewSlug } = Route.useParams();
  return (
    <InterviewReportView
      key={`${organizationSlug}:${interviewSlug}`}
      organizationSlug={organizationSlug}
      interviewSlug={interviewSlug}
    />
  );
}

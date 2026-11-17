import { createFileRoute } from '@tanstack/react-router';
import { InterviewerExpertiseView } from '@/features/interviewers/InterviewerExpertiseView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interviewers/$personSlug',
)({ component: Page });
function Page() {
  const params = Route.useParams();
  return <InterviewerExpertiseView key={JSON.stringify(params)} {...params} />;
}

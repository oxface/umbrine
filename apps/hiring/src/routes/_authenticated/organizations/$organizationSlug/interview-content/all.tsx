import { createFileRoute } from '@tanstack/react-router';
import { InterviewContentLibraryView } from '@/features/interview-content/library/InterviewContentLibraryView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interview-content/all',
)({ component: View });
function View() {
  const { organizationSlug } = Route.useParams();
  return <InterviewContentLibraryView key={organizationSlug} organizationSlug={organizationSlug} />;
}

import { createFileRoute } from '@tanstack/react-router';
import { LeaveView } from '@/features/leave/LeaveView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/leave')({
  component: LeavePage,
});

function LeavePage() {
  const { organizationSlug } = Route.useParams();

  return <LeaveView key={organizationSlug} organizationSlug={organizationSlug} />;
}

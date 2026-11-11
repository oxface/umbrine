import { createFileRoute } from '@tanstack/react-router';
import { ProfileView } from '@/features/framework/ProfileView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/target-profiles/$profileSlug',
)({ component: View });
function View() {
  const params = Route.useParams();
  return <ProfileView {...params} />;
}

import { createFileRoute } from '@tanstack/react-router';
import { ProfilesView } from '@/features/framework/ProfilesView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/target-profiles/',
)({ component: View });
function View() {
  const { organizationSlug } = Route.useParams();
  return <ProfilesView organizationSlug={organizationSlug} />;
}

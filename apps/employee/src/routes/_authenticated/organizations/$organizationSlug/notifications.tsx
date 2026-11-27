import { createFileRoute } from '@tanstack/react-router';
import { NotificationsView } from '@/features/notifications/NotificationsView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/notifications',
)({
  component: NotificationsPage,
});

function NotificationsPage() {
  const { organizationSlug } = Route.useParams();
  return <NotificationsView key={organizationSlug} organizationSlug={organizationSlug} />;
}

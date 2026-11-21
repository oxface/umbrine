import { createFileRoute } from '@tanstack/react-router';
import { InboxView } from '@/features/inbox/InboxView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/inbox')({
  component: InboxPage,
});

function InboxPage() {
  const { organizationSlug } = Route.useParams();
  return <InboxView key={organizationSlug} organizationSlug={organizationSlug} />;
}

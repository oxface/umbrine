import { createFileRoute } from '@tanstack/react-router';
import { InvitationView } from '@/features/organizations/invitations/InvitationView';

export const Route = createFileRoute('/_authenticated/invitations/$invitationToken')({
  component: RouteComponent,
});

function RouteComponent() {
  const { invitationToken } = Route.useParams();
  return <InvitationView key={[invitationToken].join(':')} invitationToken={invitationToken} />;
}

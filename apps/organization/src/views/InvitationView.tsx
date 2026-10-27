import { Link, useParams } from '@tanstack/react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Button } from '@umbrine/ui/components/button';
import { api, ApiError } from '../api';
import { useAccount } from '../account/AccountContext';
import { ErrorMessage } from '../components/ErrorMessage';

export function InvitationView() {
  const { invitationToken } = useParams({ from: '/invitations/$invitationToken' });
  return <InvitationDetails key={invitationToken} token={invitationToken} />;
}

function InvitationDetails({ token }: { token: string }) {
  const account = useAccount();
  const client = useQueryClient();
  const key = ['invitation', account.user.id, token];
  const invitation = useQuery({
    queryKey: key,
    queryFn: () => api.invitation(token),
    retry: false,
  });
  const accept = useMutation({
    mutationFn: () => api.acceptInvitation(token, account.csrfToken),
    onSuccess: async (result) => {
      client.setQueryData(key, result);
      await client.invalidateQueries({ queryKey: ['organizations', account.user.id] });
    },
  });
  if (invitation.isPending) return <p role="status">Opening invitation…</p>;
  if (invitation.error)
    return (
      <section className="panel">
        <h1>Invitation unavailable</h1>
        {invitation.error instanceof ApiError && invitation.error.status === 403 ? (
          <p>
            Sign in with the invited email address. If this is the wrong account, sign out and try
            again. The link may also be invalid; ask the organization administrator if you need
            help.
          </p>
        ) : (
          <ErrorMessage error={invitation.error} />
        )}
        <Link to="/">Your organizations</Link>
      </section>
    );
  const data = invitation.data!;
  return (
    <section className="panel">
      <p className="eyebrow">Organization invitation</p>
      <h1>Join {data.organizationName}</h1>
      {data.status === 'Pending' ? (
        <>
          <p>Accept this invitation to join {data.organizationName} as a member.</p>
          <ErrorMessage error={accept.error} />
          <Button type="button" disabled={accept.isPending} onClick={() => accept.mutate()}>
            {accept.isPending ? 'Joining…' : 'Accept invitation'}
          </Button>
        </>
      ) : data.status === 'Accepted' ? (
        <>
          <p role="status">This invitation has already been accepted.</p>
          {data.hasActiveMembership ? (
            <Link
              to="/organizations/$organizationSlug"
              params={{ organizationSlug: data.organizationSlug }}
            >
              Open organization
            </Link>
          ) : (
            <p>
              Your membership is currently inactive. Contact an organization administrator;
              accepting this link again cannot restore access.
            </p>
          )}
        </>
      ) : (
        <p>
          This invitation is {data.status.toLowerCase()}. Ask an organization administrator for a
          new invitation.
        </p>
      )}
    </section>
  );
}

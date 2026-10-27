import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { Badge } from '@umbrine/ui/components/badge';
import { useInvitations } from '../hooks/useInvitations';
import { ErrorMessage } from '@umbrine/ui/components/error-message';

export function InvitationsPanel({ organizationSlug }: { organizationSlug: string }) {
  const { invitations, create, revoke } = useInvitations(organizationSlug);
  const link = create.data
    ? new URL(`/invitations/${create.data.token}`, window.location.origin).href
    : null;
  return (
    <section className="panel invitations" aria-labelledby="invitations-heading">
      <h2 id="invitations-heading">Invitations</h2>
      <p>
        Invite a colleague using their sign-in email. Accepting adds a member; business permissions
        are assigned separately.
      </p>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          const value = new FormData(event.currentTarget).get('email');
          create.mutate(typeof value === 'string' ? value : '');
        }}
      >
        <label htmlFor="invitation-email">Recipient email</label>
        <Input
          id="invitation-email"
          name="email"
          type="email"
          maxLength={254}
          required
          autoComplete="off"
        />
        <ErrorMessage error={create.error} />
        <Button type="submit" disabled={create.isPending}>
          {create.isPending ? 'Creating…' : 'Send invitation'}
        </Button>
      </form>
      {link && (
        <div role="status">
          <label htmlFor="invitation-link">Invitation link</label>
          <Input
            id="invitation-link"
            value={link}
            readOnly
            onFocus={(event) => event.currentTarget.select()}
          />
          <p className="note">
            Invitation email queued. You can also copy this link to share it directly. It expires
            after seven days. Forwarding it does not let another account join.
          </p>
        </div>
      )}
      {invitations.isPending && <p role="status">Loading invitations…</p>}
      <ErrorMessage error={invitations.error} />
      <ErrorMessage error={revoke.error} />
      <ul className="invitation-list">
        {invitations.data?.map((invitation) => (
          <li key={invitation.id}>
            <div>
              <strong>{invitation.email}</strong>{' '}
              <Badge variant="secondary">{invitation.status}</Badge>
            </div>
            <small>
              Expires{' '}
              <time dateTime={invitation.expiresAt}>
                {new Date(invitation.expiresAt).toLocaleString()}
              </time>
            </small>
            {(invitation.status === 'Pending' || invitation.status === 'Expired') && (
              <Button
                type="button"
                variant="link"
                disabled={revoke.isPending}
                onClick={() => revoke.mutate(invitation)}
              >
                Revoke invitation
              </Button>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}

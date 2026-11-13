import { CheckIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Link } from '@tanstack/react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Button } from '@umbrine/ui/components/button';
import { api, ApiError } from '../api';
import { useAccount } from '@umbrine/auth';
import { ErrorMessage } from '@umbrine/ui/components/error-message';

export function InvitationView({ invitationToken }: { invitationToken: string }) {
  return <InvitationDetails key={invitationToken} token={invitationToken} />;
}

function InvitationDetails({ token }: { token: string }) {
  const { t } = useTranslation('organization');
  const account = useAccount();
  const client = useQueryClient();
  const key = ['invitation', account.user.id, token];
  const invitation = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: key,
    queryFn: () => api.invitation(token),
    retry: false,
  });
  const accept = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.acceptInvitation(token),
    onSuccess: async (result) => {
      client.setQueryData(key, result);
      await client.invalidateQueries({ queryKey: ['organizations', account.user.id] });
    },
  });
  if (invitation.isPending)
    return <p role="status">{t(($) => $['invitationView.openingInvitation'])}</p>;
  if (invitation.error)
    return (
      <section className="panel">
        <h1>{t(($) => $['invitationView.invitationUnavailable'])}</h1>
        {invitation.error instanceof ApiError && invitation.error.status === 403 ? (
          <p>{t(($) => $['invitationView.signInWithTheInvitedEmailAddressIf'])}</p>
        ) : (
          <ErrorMessage error={invitation.error} />
        )}
        <Link to="/">{t(($) => $['invitationView.yourOrganizations'])}</Link>
      </section>
    );
  const data = invitation.data!;

  return (
    <section className="panel">
      <p className="eyebrow">{t(($) => $['invitationView.organizationInvitation'])}</p>
      <h1>
        {t(($) => $['invitationView.joinOrganization'], { organization: data.organizationName })}
      </h1>
      {data.status === 'Pending' ? (
        <>
          <p>
            {t(($) => $['invitationView.acceptDescription'], {
              organization: data.organizationName,
            })}
          </p>
          <ErrorMessage error={accept.error} />
          <Button type="button" disabled={accept.isPending} onClick={() => accept.mutate()}>
            <CheckIcon aria-hidden="true" />
            {accept.isPending
              ? t(($) => $['invitationView.joining'])
              : t(($) => $['invitationView.acceptInvitation'])}
          </Button>
        </>
      ) : data.status === 'Accepted' ? (
        <>
          <p role="status">{t(($) => $['invitationView.thisInvitationHasAlreadyBeenAccepted'])}</p>
          {data.hasActiveMembership ? (
            <Link
              to="/organizations/$organizationSlug"
              params={{ organizationSlug: data.organizationSlug }}
            >
              {t(($) => $['invitationView.openOrganization'])}
            </Link>
          ) : (
            <p>
              {t(($) => $['invitationView.yourMembershipIsCurrentlyInactiveContactAnOrganization'])}
            </p>
          )}
        </>
      ) : (
        <p>
          {data.status === 'Expired'
            ? t(($) => $['invitationView.expired'])
            : data.status === 'Revoked'
              ? t(($) => $['invitationView.revoked'])
              : t(($) => $['invitationView.closedGeneric'])}
        </p>
      )}
    </section>
  );
}

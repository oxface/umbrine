import { SendIcon, BanIcon } from 'lucide-react';
import { invitationStatusLabel } from './invitation-labels';
import { useLocale, useTranslation, formatDateTime } from '@umbrine/i18n';
import { Card, CardHeader, CardDescription, CardContent } from '@umbrine/ui/components/card';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { useInvitations } from './useInvitations';
import { ErrorMessage } from '@umbrine/ui/components/error-message';

export function InvitationsPanel({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('organization');
  const locale = useLocale();

  const { invitations, create, revoke, page, setPage } = useInvitations(organizationSlug);
  const link = create.data
    ? new URL(`/invitations/${create.data.token}`, window.location.origin).href
    : null;
  return (
    <Card role="region" aria-labelledby="invitations-heading">
      <CardHeader>
        <h2 id="invitations-heading" className="m-0 text-base font-semibold">
          {t(($) => $['invitationsPanel.invitations'])}
        </h2>
        <CardDescription>
          {t(($) => $['invitationsPanel.inviteAColleagueUsingTheirSignInEmail'])}
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-5">
        <form
          className="space-y-3"
          onSubmit={(event) => {
            event.preventDefault();
            const value = new FormData(event.currentTarget).get('email');
            create.mutate(typeof value === 'string' ? value : '');
          }}
        >
          <label htmlFor="invitation-email">{t(($) => $['invitationsPanel.recipientEmail'])}</label>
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
            <SendIcon aria-hidden="true" />
            {create.isPending
              ? t(($) => $['invitationsPanel.creating'])
              : t(($) => $['invitationsPanel.sendInvitation'])}
          </Button>
        </form>
        {link && (
          <div role="status">
            <label htmlFor="invitation-link">
              {t(($) => $['invitationsPanel.invitationLink'])}
            </label>
            <Input
              id="invitation-link"
              value={link}
              readOnly
              onFocus={(event) => event.currentTarget.select()}
            />
            <p className="note">
              {t(($) => $['invitationsPanel.invitationEmailQueuedYouCanAlsoCopyThis'])}
            </p>
          </div>
        )}
        {invitations.isPending && (
          <p role="status">{t(($) => $['invitationsPanel.loadingInvitations'])}</p>
        )}
        <ErrorMessage error={invitations.error} />
        <ErrorMessage error={revoke.error} />
        <ul className="invitation-list">
          {invitations.data?.items.map((invitation) => (
            <li key={invitation.id}>
              <div>
                <strong>{invitation.email}</strong>{' '}
                <Badge variant="secondary">
                  {invitationStatusLabel(invitation.status, locale)}
                </Badge>
              </div>
              <small>
                {t(($) => $['invitationsPanel.expires'])}{' '}
                <time dateTime={invitation.expiresAt}>
                  {formatDateTime(invitation.expiresAt, undefined, locale)}
                </time>
              </small>
              {(invitation.status === 'Pending' || invitation.status === 'Expired') && (
                <Button
                  type="button"
                  variant="link"
                  disabled={revoke.isPending}
                  onClick={() => revoke.mutate(invitation)}
                >
                  <BanIcon aria-hidden="true" />
                  {t(($) => $['invitationsPanel.revokeInvitation'])}
                </Button>
              )}
            </li>
          ))}
        </ul>
        {invitations.data && Number(invitations.data.totalCount) > 0 && (
          <CollectionPagination
            compact
            total={Number(invitations.data.totalCount)}
            pageIndex={Number(invitations.data.pageIndex)}
            pageSize={page.size}
            onPageChange={(index) => setPage((current) => ({ ...current, index }))}
            onPageSizeChange={(size) => setPage({ index: 0, size })}
          />
        )}
      </CardContent>
    </Card>
  );
}

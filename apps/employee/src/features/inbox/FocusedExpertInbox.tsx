import { Link } from '@tanstack/react-router';
import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { buttonVariants } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { employeeNotificationsKey } from '../notifications/api';
import { InboxExpertTask } from './InboxExpertTask';
import type { ExpertResponse } from './useExpertInboxTask';

export function FocusedExpertInbox({
  organizationSlug,
  invitationId,
}: {
  organizationSlug: string;
  invitationId: string;
}) {
  const { t } = useTranslation('employee');
  const { t: projects } = useTranslation('projects');
  const { user } = useAccount();
  const client = useQueryClient();
  const [decision, setDecision] = useState<ExpertResponse>();
  const refresh = () =>
    client.invalidateQueries({ queryKey: employeeNotificationsKey(user.id, organizationSlug) });

  return (
    <PageLayout>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="m-0">{t(($) => $.openExpertInvitation)}</h1>
        <Link
          to="/organizations/$organizationSlug/inbox"
          params={{ organizationSlug }}
          search={{}}
          className={buttonVariants({ variant: 'outline' })}
        >
          {t(($) => $.backToInbox)}
        </Link>
      </div>
      {decision ? (
        <SaveStatus
          state="saved"
          label={projects(
            ($) =>
              $[decision === 'Accepted' ? 'expertInvitationAccepted' : 'expertInvitationDeclined'],
          )}
        />
      ) : (
        <InboxExpertTask
          organizationSlug={organizationSlug}
          id={invitationId}
          refreshInbox={refresh}
          onResolved={async (status) => {
            setDecision(status);
            await refresh();
          }}
        />
      )}
    </PageLayout>
  );
}

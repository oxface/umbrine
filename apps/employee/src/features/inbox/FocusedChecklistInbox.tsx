import { Link } from '@tanstack/react-router';
import { useCallback } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { buttonVariants } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { InboxTaskWorkspace } from './InboxTaskWorkspace';
import { UnavailableTask } from './UnavailableTask';
import type { ChecklistInboxFocus } from './checklist-inbox-links';
import { useChecklistInboxFocus } from './useChecklistInboxFocus';

export function FocusedChecklistInbox({
  organizationSlug,
  focus,
}: {
  organizationSlug: string;
  focus: ChecklistInboxFocus;
}) {
  const { t } = useTranslation('employee');
  const { query, unavailable, completed, resolve } = useChecklistInboxFocus(
    organizationSlug,
    focus,
  );
  const focusHeading = useCallback((element: HTMLHeadingElement | null) => element?.focus(), []);

  return (
    <PageLayout>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="m-0">{t(($) => $.inbox)}</h1>
        <Link
          to="/organizations/$organizationSlug/inbox"
          params={{ organizationSlug }}
          search={{}}
          className={buttonVariants({ variant: 'outline' })}
        >
          {t(($) => $.backToInbox)}
        </Link>
      </div>
      {completed ? (
        <SaveStatus
          state="saved"
          label={t(
            ($) =>
              $[focus.process === 'onboarding' ? 'onboardingCompleted' : 'offboardingCompleted'],
          )}
        />
      ) : unavailable ? (
        <UnavailableTask />
      ) : (
        <QueryContent state={query} loading={t(($) => $.loading)}>
          {(item) => (
            <InboxTaskWorkspace
              headingRef={focusHeading}
              organizationSlug={organizationSlug}
              item={item}
              refreshInbox={query.refetch}
              onResolved={resolve}
            />
          )}
        </QueryContent>
      )}
    </PageLayout>
  );
}

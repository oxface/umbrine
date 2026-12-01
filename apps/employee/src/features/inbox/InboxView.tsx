import { ContextHelp } from '@umbrine/app-shell/help';
import { useEffect, useRef } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { inboxTaskKey } from './inbox-item';
import { InboxTaskList } from './InboxTaskList';
import { InboxTaskWorkspace } from './InboxTaskWorkspace';
import { useInbox } from './useInbox';

export function InboxView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');
  const { t: growthText } = useTranslation('objectiveReviews');
  const { t: projectText } = useTranslation('projects');
  const { t: leaveText } = useTranslation('leave');
  const {
    query,
    pageIndex,
    pageSize,
    selectedKey,
    outcome,
    selectTask,
    changePage,
    resolveTask,
    refreshInbox,
  } = useInbox(organizationSlug);
  const heading = useRef<HTMLHeadingElement>(null);
  const taskHeading = useRef<HTMLHeadingElement>(null);
  const previousSelection = useRef<string | undefined>(undefined);

  useEffect(() => {
    if (selectedKey) taskHeading.current?.focus();
    else if (previousSelection.current || outcome) heading.current?.focus();
    previousSelection.current = selectedKey;
  }, [selectedKey, outcome]);

  return (
    <div className="flex flex-col gap-6 lg:border-x lg:border-border lg:px-5 lg:pb-5">
      <header className={selectedKey ? 'sr-only lg:not-sr-only' : undefined}>
        <div className="flex flex-wrap items-center gap-2">
          <h1 ref={heading} tabIndex={-1} className="m-0">
            {t(($) => $.inbox)}
          </h1>
          <ContextHelp article="employee/personal-work" section="inbox" label={t(($) => $.inbox)} />
        </div>
      </header>
      {outcome && (
        <p role="status" className="rounded-lg border border-border bg-card px-4 py-2 text-sm">
          {outcome.kind === 'growth'
            ? growthText(($) => $[outcome.status])
            : outcome.kind === 'expert'
              ? projectText(
                  ($) =>
                    $[
                      outcome.status === 'Accepted'
                        ? 'expertInvitationAccepted'
                        : 'expertInvitationDeclined'
                    ],
                )
              : outcome.kind === 'onboarding'
                ? t(($) => $.onboardingCompleted)
                : outcome.kind === 'offboarding'
                  ? t(($) => $.offboardingCompleted)
                  : leaveText(($) => $.decisionSaved)}
        </p>
      )}
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) => (
          <div className="grid items-start gap-4 lg:grid-cols-[15rem_1px_minmax(0,1fr)] lg:gap-x-3">
            <InboxTaskList
              data={data}
              selectedKey={selectedKey}
              pageIndex={pageIndex}
              pageSize={pageSize}
              onSelect={selectTask}
              onPageChange={changePage}
            />
            {(selectedKey || data.items.length > 0) && (
              <div aria-hidden="true" className="hidden self-stretch bg-border lg:block" />
            )}
            {selectedKey ? (
              <InboxTaskWorkspace
                key={selectedKey}
                headingRef={taskHeading}
                organizationSlug={organizationSlug}
                item={data.items.find((item) => inboxTaskKey(item) === selectedKey)}
                refreshInbox={refreshInbox}
                onBack={selectTask}
                onResolved={resolveTask}
              />
            ) : data.items.length > 0 ? (
              <p className="hidden rounded-xl border border-border bg-card p-5 text-muted-foreground lg:block">
                {t(($) => $.chooseTask)}
              </p>
            ) : null}
          </div>
        )}
      </QueryContent>
    </div>
  );
}

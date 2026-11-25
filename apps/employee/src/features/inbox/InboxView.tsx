import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useAccount } from '@umbrine/auth';
import type { Review } from '@umbrine/growth-objective-work';
import { useTranslation, useLocale } from '@umbrine/i18n';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { Progress } from '@umbrine/ui/components/progress';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useUnsavedChangesController } from '@umbrine/ui/components/unsaved-changes';
import { formatAbsenceDates } from '../leave/leave-presentation';
import {
  employeeInboxKey,
  isLeaveInboxItem,
  loadInbox,
  type InboxItem,
  type InboxPage,
  type ObjectiveInboxItem,
} from './api';
import { InboxChecklistTask } from './InboxChecklistTask';
import { InboxLeaveTask } from './InboxLeaveTask';
import { InboxTask, UnavailableTask } from './InboxTask';

const growthOrigin = (import.meta.env.VITE_GROWTH_ORIGIN as string | undefined)?.replace(
  /\/+$/,
  '',
);

function objectiveHref(organizationSlug: string, item: ObjectiveInboxItem) {
  const search = item.action === 'ReviseClaim' ? '?own=true' : '';
  return `${growthOrigin ?? ''}/organizations/${encodeURIComponent(organizationSlug)}/reviews/${encodeURIComponent(item.objectiveSlug)}${search}`;
}

type InboxOutcome =
  { kind: 'growth'; status: Review['status'] } | { kind: 'leave' | 'onboarding' | 'offboarding' };

export function InboxView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');
  const { t: growthText } = useTranslation('objectiveReviews');
  const { t: leaveText } = useTranslation('leave');
  const locale = useLocale();
  const { user } = useAccount();
  const { confirm } = useUnsavedChangesController();
  const client = useQueryClient();
  const [pageIndex, setPageIndex] = useState(0);
  const [pageSize, setPageSize] = useState(25);
  const [selected, setSelected] = useState<InboxItem>();
  const [outcome, setOutcome] = useState<InboxOutcome>();
  const heading = useRef<HTMLHeadingElement>(null);
  const taskHeading = useRef<HTMLHeadingElement>(null);
  const inboxKey = employeeInboxKey(user.id, organizationSlug);
  const pageKey = [...inboxKey, pageIndex, pageSize];
  const query = useQuery({
    queryKey: pageKey,
    queryFn: () => loadInbox(organizationSlug, pageIndex, pageSize),
    meta: { errorDisplay: 'inline' },
  });
  const { refetch } = query;
  const refreshInbox = useCallback(() => refetch(), [refetch]);

  useEffect(() => {
    const refreshRestoredPage = (event: PageTransitionEvent) => {
      if (event.persisted) void refreshInbox();
    };
    window.addEventListener('pageshow', refreshRestoredPage);
    return () => window.removeEventListener('pageshow', refreshRestoredPage);
  }, [refreshInbox]);

  useEffect(() => {
    if (selected) taskHeading.current?.focus();
    else if (outcome) heading.current?.focus();
  }, [selected, outcome]);

  const selectTask = async (item?: InboxItem) => {
    if (item?.id === selected?.id && item?.action === selected?.action) return;
    if (!(await confirm())) return;
    setOutcome(undefined);
    setSelected(item);
    if (!item) requestAnimationFrame(() => heading.current?.focus());
  };

  const changePage = async (index: number, size = pageSize) => {
    if (!(await confirm())) return;
    setSelected(undefined);
    setPageIndex(index);
    setPageSize(size);
  };

  const resolve = async (item: InboxItem, result: InboxOutcome) => {
    client.setQueryData<InboxPage>(pageKey, (current) => {
      if (!current) return current;
      const items = current.items.filter((row) => row.id !== item.id || row.action !== item.action);
      return {
        ...current,
        items,
        totalCount: Number(current.totalCount) - (current.items.length - items.length),
      };
    });
    setSelected((current) =>
      current?.id === item.id && current.action === item.action ? undefined : current,
    );
    setOutcome(result);
    await client.invalidateQueries({ queryKey: inboxKey });
  };

  return (
    <div className="flex flex-col gap-6 lg:border-x lg:border-border lg:px-5 lg:pb-5">
      <header className={selected ? 'sr-only lg:not-sr-only' : undefined}>
        <h1 ref={heading} tabIndex={-1} className="m-0">
          {t(($) => $.inbox)}
        </h1>
      </header>
      {outcome && (
        <p role="status" className="rounded-lg border border-border bg-card px-4 py-2 text-sm">
          {outcome.kind === 'growth'
            ? growthText(($) => $[outcome.status])
            : outcome.kind === 'onboarding'
              ? t(($) => $.onboardingCompleted)
              : outcome.kind === 'offboarding'
                ? t(($) => $.offboardingCompleted)
                : leaveText(($) => $.decisionSaved)}
        </p>
      )}
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) => {
          const active =
            selected &&
            data.items.find((item) => item.id === selected.id && item.action === selected.action);
          const checklist = active?.offboarding ?? active?.onboarding;
          const checklistProcess = active?.offboarding ? 'offboarding' : 'onboarding';
          const leave = active && isLeaveInboxItem(active) ? active : undefined;
          const objective =
            active?.objectiveSlug && !leave
              ? { ...active, objectiveSlug: active.objectiveSlug }
              : undefined;
          return (
            <div className="grid items-start gap-4 lg:grid-cols-[15rem_1px_minmax(0,1fr)] lg:gap-x-3">
              <section
                aria-label={t(($) => $.pendingWork)}
                className={`min-w-0 lg:sticky lg:top-4 lg:max-h-[calc(100dvh-2rem)] lg:overflow-y-auto lg:px-0.5 ${selected ? 'hidden lg:block' : ''}`}
              >
                {data.items.length ? (
                  <ul className="m-0 grid list-none gap-2 p-0">
                    {data.items.map((item) => {
                      const isLeave = isLeaveInboxItem(item);
                      return (
                        <li key={`${item.id}:${item.action}`} className="min-w-0">
                          <button
                            type="button"
                            aria-pressed={item === active}
                            onClick={() => void selectTask(item)}
                            className="block w-full min-w-0 space-y-1 rounded-lg border border-border bg-card p-3 text-start wrap-break-word hover:border-primary/60 focus-visible:outline-2 focus-visible:outline-ring aria-pressed:border-primary aria-pressed:bg-accent"
                          >
                            <span className="block text-sm font-medium text-primary">
                              {t(($) => $[item.action])}
                            </span>
                            <span className="block font-medium">
                              {isLeave
                                ? item.displayName
                                : item.title || t(($) => $.untitledObjective)}
                            </span>
                            {item.assessment && (
                              <span className="block text-sm text-muted-foreground">
                                {item.assessment.stageName}
                              </span>
                            )}
                            {isLeave ? (
                              <span className="block text-sm text-muted-foreground">
                                {formatAbsenceDates(locale, item.leave)}
                              </span>
                            ) : item.action !== 'ReviseClaim' ? (
                              <span className="block text-sm text-muted-foreground">
                                {item.displayName}
                              </span>
                            ) : null}
                          </button>
                        </li>
                      );
                    })}
                  </ul>
                ) : (
                  <p role="status" className="rounded-lg border border-border bg-card p-3">
                    {t(($) => $[pageIndex > 0 ? 'empty' : 'emptyInbox'])}
                  </p>
                )}
                {data.items.length && (Number(data.totalCount) > pageSize || pageIndex > 0) ? (
                  <div className="mt-3 rounded-lg border border-border bg-card">
                    <CollectionPagination
                      compact
                      total={Number(data.totalCount)}
                      pageIndex={pageIndex}
                      pageSize={pageSize}
                      onPageChange={(index) => void changePage(index)}
                      onPageSizeChange={(size) => void changePage(0, size)}
                    />
                  </div>
                ) : !data.items.length && pageIndex > 0 ? (
                  <Button variant="outline" className="mt-3" onClick={() => void changePage(0)}>
                    {t(($) => $.firstPage)}
                  </Button>
                ) : null}
              </section>
              {(selected || data.items.length > 0) && (
                <div aria-hidden="true" className="hidden self-stretch bg-border lg:block" />
              )}
              {selected ? (
                <section
                  aria-label={t(($) => $.workspace)}
                  className="min-w-0 space-y-5 rounded-xl border border-border bg-card p-4 sm:p-5"
                >
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div className="min-w-0 space-y-2">
                      <Button
                        variant="ghost"
                        className="lg:hidden"
                        onClick={() => void selectTask()}
                      >
                        {t(($) => $.backToInbox)}
                      </Button>
                      <div>
                        <p className="text-sm font-medium text-primary">
                          {active && t(($) => $[active.action])}
                        </p>
                        <h2 ref={taskHeading} tabIndex={-1} className="wrap-break-word">
                          {leave
                            ? leave.displayName
                            : active
                              ? active.title || t(($) => $.untitledObjective)
                              : t(($) => $.workspace)}
                        </h2>
                        {active && !leave && active.action !== 'ReviseClaim' && (
                          <p className="text-sm text-muted-foreground">{active.displayName}</p>
                        )}
                      </div>
                    </div>
                    {objective && (
                      <a
                        className="text-sm font-medium text-primary hover:underline"
                        href={objectiveHref(organizationSlug, objective)}
                        target="_blank"
                        rel="noopener"
                      >
                        {t(($) => $.openGrowth)}
                        <span className="sr-only"> {t(($) => $.opensInNewTab)}</span>
                      </a>
                    )}
                  </div>
                  {leave ? (
                    <InboxLeaveTask
                      key={`${leave.id}:${leave.action}`}
                      organizationSlug={organizationSlug}
                      userId={user.id}
                      item={leave}
                      onResolved={() => resolve(selected, { kind: 'leave' })}
                      refreshInbox={refreshInbox}
                    />
                  ) : checklist ? (
                    <InboxChecklistTask
                      key={checklist.activityId}
                      organizationSlug={organizationSlug}
                      item={checklist}
                      process={checklistProcess}
                      onResolved={() => resolve(selected, { kind: checklistProcess })}
                      refreshInbox={refreshInbox}
                    />
                  ) : active?.assessment ? (
                    <AssessmentSummary
                      organizationSlug={organizationSlug}
                      itemId={active.id}
                      assessment={active.assessment}
                    />
                  ) : objective ? (
                    <InboxTask
                      key={`${objective.id}:${objective.action}`}
                      organizationSlug={organizationSlug}
                      userId={user.id}
                      item={objective}
                      onResolved={(saved) =>
                        resolve(selected, { kind: 'growth', status: saved.status })
                      }
                      refreshInbox={refreshInbox}
                    />
                  ) : (
                    <UnavailableTask />
                  )}
                </section>
              ) : data.items.length ? (
                <p className="hidden rounded-xl border border-border bg-card p-5 text-muted-foreground lg:block">
                  {t(($) => $.chooseTask)}
                </p>
              ) : null}
            </div>
          );
        }}
      </QueryContent>
    </div>
  );
}

function AssessmentSummary({
  organizationSlug,
  itemId,
  assessment,
}: {
  organizationSlug: string;
  itemId: string;
  assessment: NonNullable<InboxItem['assessment']>;
}) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const path = `/organizations/${encodeURIComponent(organizationSlug)}/performance-reviews/${assessment.reviewId}`;
  const search = new URLSearchParams({ participantId: itemId });
  const skillCount = Number(assessment.skillCount);
  const recorded = Number(assessment.recordedCount);
  return (
    <div className="space-y-4">
      <div className="space-y-1 text-sm">
        <p>{assessment.stageName}</p>
        {assessment.dueOn && (
          <p className="text-muted-foreground">
            {t(($) => $.assessmentDue, {
              date: new Intl.DateTimeFormat(locale, {
                dateStyle: 'medium',
                timeZone: 'UTC',
              }).format(new Date(assessment.dueOn)),
            })}
          </p>
        )}
        <p>
          {assessment.needsRevision
            ? t(($) => $.assessmentRevision, { count: skillCount })
            : t(($) => $.assessmentProgress, {
                recorded,
                total: skillCount,
              })}
        </p>
      </div>
      {!assessment.needsRevision && skillCount > 0 && (
        <Progress
          aria-label={t(($) => $.recordedSkills)}
          className="max-w-md"
          value={recorded}
          max={skillCount}
        />
      )}
      <a className={buttonVariants()} href={`${growthOrigin ?? ''}${path}?${search}`}>
        {t(($) => $.resumeAssessment)}
      </a>
    </div>
  );
}

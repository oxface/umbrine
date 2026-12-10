import {
  TimeEntryFilters,
  TimeEntryList,
  TimeEntrySelectionSummary,
  entryStatuses,
  entryVersion,
  useApproveTimeEntries,
  useTimeEntryFilters,
  type ReportingPeriodDates,
  type TimeEntry,
} from '@umbrine/time-reporting-work';
import { useState } from 'react';
import { customerApplicationHref } from '@umbrine/app-shell/customer-applications';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useProjectPermissions } from '../projects/useProjectPermissions';
import { ReviewTimeEntry } from './ReviewTimeEntry';

type ReviewStatusFilter = 'all' | 'submitted' | 'approved';

export function ProjectReviewEntries({
  organizationSlug,
  period,
  reviewerPersonId,
  initialProject,
  initialWeekDate,
}: {
  organizationSlug: string;
  period: ReportingPeriodDates;
  reviewerPersonId: string | null | undefined;
  initialProject?: { id: string; name: string };
  initialWeekDate?: string;
}) {
  const { t } = useTranslation('timeReporting');
  const filters = useTimeEntryFilters({
    organizationSlug,
    period,
    own: false,
    initialProject,
    initialWeekDate,
  });
  const permissions = useProjectPermissions(organizationSlug);
  const coverageSearch = new URLSearchParams({
    coverage: 'people',
    period: filters.span === 'week' ? 'Week' : 'Month',
    date: filters.span === 'week' ? filters.weekDate : period.month,
  });
  const peopleCoverageHref =
    permissions.includes('time-reporting.coverage.view') &&
    import.meta.env.VITE_ORGANIZATION_ORIGIN &&
    `${customerApplicationHref('organization', import.meta.env, organizationSlug)}?${coverageSearch}`;
  const approve = useApproveTimeEntries(organizationSlug);
  const [status, setStatus] = useState<ReviewStatusFilter>('all');
  const [openEntry, setOpenEntry] = useState<TimeEntry>();
  const [selected, setSelected] = useState(new Map<string, TimeEntry['version']>());
  const [selectionNotice, setSelectionNotice] = useState<'none' | 'pending' | 'visible'>('none');
  const [outcome, setOutcome] = useState<
    'approvalSucceeded' | 'returnSucceeded' | 'reallocationReviewRecorded'
  >();
  const [approvedCount, setApprovedCount] = useState(0);
  useUnsavedChanges(approve.isPending);

  const readError = filters.result.error;
  const canViewSelection = !(
    readError instanceof ApiError && [401, 403, 404].includes(readError.status)
  );
  const entries = (filters.result.data?.entries ?? []).filter(
    (entry) => status === 'all' || entry.status === entryStatuses[status],
  );
  function canApprove(entry: TimeEntry) {
    return (
      Boolean(reviewerPersonId) &&
      entry.personId !== reviewerPersonId &&
      entry.status === entryStatuses.submitted &&
      !entry.isInClosedMonth &&
      !entry.reallocation?.projectApproved
    );
  }

  const submitted = entries.filter(canApprove);
  const selectedEntries = submitted.filter((entry) => selected.get(entry.id) === entry.version);
  const selection = selectedEntries.map(entryVersion);
  const disabled = approve.isPending;

  // Reconcile any available snapshot, but wait for the batch outcome before announcing a change
  // observed during approval: the refresh may just be showing the result of our own write.
  if (filters.result.data && selectedEntries.length < selected.size) {
    setSelected(
      new Map(selection.map(({ entryId, expectedVersion }) => [entryId, expectedVersion])),
    );
    if (selectionNotice === 'none') setSelectionNotice(disabled ? 'pending' : 'visible');
  }
  if (!disabled && selectionNotice === 'pending') setSelectionNotice('visible');

  function clearSelection() {
    setSelected(new Map());
    setSelectionNotice('none');
    approve.reset();
  }

  function toggleEntry(entryId: string, checked: boolean) {
    approve.reset();
    const entry = submitted.find((item) => item.id === entryId);
    if (!entry) return;

    setSelected((current) => {
      const next = new Map(current);
      if (checked) next.set(entryId, entry.version);
      else next.delete(entryId);

      return next;
    });
  }

  function approveSelection() {
    setOutcome(undefined);
    setApprovedCount(0);
    approve.mutate(selection, {
      onSuccess: (approved) => {
        setSelected(new Map());
        setSelectionNotice((notice) => (notice === 'pending' ? 'none' : notice));
        const waiting = approved.filter((entry) => entry.reallocation?.projectApproved).length;
        setApprovedCount(approved.length - waiting);
        if (waiting) setOutcome('reallocationReviewRecorded');
      },
    });
  }

  return (
    <Card size="sm" className="gap-3">
      <CardHeader>
        <CollectionToolbar className="justify-between">
          <h2 className="m-0 text-base font-semibold">{t(($) => $.reviewList)}</h2>
          {submitted.length > 0 && (
            <div className="flex flex-wrap items-center gap-3">
              <label className="flex items-center gap-2 text-sm">
                <Checkbox
                  checked={selection.length === submitted.length}
                  indeterminate={selection.length > 0 && selection.length < submitted.length}
                  disabled={disabled}
                  onCheckedChange={(checked) => {
                    approve.reset();
                    setSelected(
                      new Map(checked ? submitted.map((entry) => [entry.id, entry.version]) : []),
                    );
                  }}
                />
                {t(($) => $.selectSubmittedInView)}
              </label>
              {selectedEntries.length > 0 && (
                <TimeEntrySelectionSummary entries={selectedEntries} />
              )}
              <Button
                size="sm"
                disabled={disabled || selection.length === 0}
                onClick={approveSelection}
              >
                {t(($) => $.approveSelection, { count: selection.length })}
              </Button>
            </div>
          )}
          {peopleCoverageHref && (
            <a
              href={peopleCoverageHref}
              className={buttonVariants({ size: 'sm', variant: 'outline' })}
            >
              {t(($) => $.openPeopleCoverage)}
            </a>
          )}
        </CollectionToolbar>
      </CardHeader>
      <CardContent className="grid gap-2">
        {outcome && (
          <p className="m-0 text-sm text-muted-foreground" role="status">
            {t(($) => $[outcome])}
          </p>
        )}
        {approvedCount > 0 && (
          <p className="m-0 text-sm text-muted-foreground" role="status">
            {t(($) => $.batchApprovalSucceeded, { count: approvedCount })}
          </p>
        )}
        {selectionNotice === 'visible' && (
          <p className="m-0 text-sm text-muted-foreground" role="status">
            {t(($) => $.reviewSelectionChanged)}
          </p>
        )}
        <ErrorMessage error={approve.error} />
        <TimeEntryFilters
          filters={filters}
          disabled={disabled}
          onChange={clearSelection}
          additionalFilter={{
            active: status !== 'all',
            clear: () => setStatus('all'),
            content: (
              <FieldSelect
                label={t(($) => $.status)}
                className="flex-[1_1_12rem] gap-1 lg:flex-[0_1_12rem] [&_[data-slot=input-group]]:h-9 [&_[data-slot=input-group-control]]:h-full"
                value={status}
                options={[
                  { value: 'all', label: t(($) => $.allReviewStatuses) },
                  { value: 'submitted', label: t(($) => $.awaitingApproval) },
                  { value: 'approved', label: t(($) => $.approved) },
                ]}
                onChange={(value) => {
                  if (value !== 'all' && value !== 'submitted' && value !== 'approved') return;
                  setStatus(value);
                  clearSelection();
                }}
                disabled={disabled}
              />
            ),
          }}
        />
        <QueryContent state={filters.result} loading={t(($) => $.reviewersLoading)}>
          {({ unfiltered }) =>
            entries.length > 0 ? (
              <TimeEntryList
                entries={entries}
                showPerson
                selection={{
                  ids: new Set(selection.map((entry) => entry.entryId)),
                  busy: disabled,
                  isSelectable: canApprove,
                  toggle: toggleEntry,
                }}
                onOpen={(entry) => {
                  if (disabled) return;
                  setOutcome(undefined);
                  setApprovedCount(0);
                  setOpenEntry(entry);
                }}
              />
            ) : (
              <p className="m-0 text-sm text-muted-foreground">
                {t(
                  ($) =>
                    $[
                      unfiltered.length || filters.span !== 'month' || status !== 'all'
                        ? 'noMatchingEntries'
                        : 'noReviews'
                    ],
                )}
              </p>
            )
          }
        </QueryContent>
        {openEntry && canViewSelection && (
          <ReviewTimeEntry
            organizationSlug={organizationSlug}
            entry={openEntry}
            canApprove={canApprove(openEntry)}
            onClose={() => setOpenEntry(undefined)}
            onReviewed={(action) => {
              setOpenEntry(undefined);
              setSelected((current) => {
                const next = new Map(current);
                next.delete(openEntry.id);
                return next;
              });
              setOutcome(
                action === 'approve'
                  ? 'approvalSucceeded'
                  : action === 'return'
                    ? 'returnSucceeded'
                    : 'reallocationReviewRecorded',
              );
            }}
          />
        )}
      </CardContent>
    </Card>
  );
}

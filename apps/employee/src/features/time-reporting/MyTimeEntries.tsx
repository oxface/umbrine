import {
  TimeEntryDetails,
  TimeEntryFilters,
  TimeEntryList,
  TimeEntrySelectionSummary,
  entrySelectionAction,
  entryStatuses,
  reportingMonthFor,
  useTimeEntryFilters,
  useChangeEntrySelection,
  type ReportingPeriod,
  type TimeEntry,
} from '@umbrine/time-reporting-work';
import { useEffect, useState } from 'react';
import { PlusIcon, SparklesIcon } from 'lucide-react';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { HoursReallocationEditor } from './HoursReallocationEditor';
import { HoursAdjustmentEditor } from './HoursAdjustmentEditor';
import { TimeEntryEditor } from './TimeEntryEditor';
import { TimeEntryReviewRouting } from './TimeEntryReviewRouting';
import { TimeEntryDraftAssistant } from './drafting/TimeEntryDraftAssistant';
import { MyReportingCoverage } from './MyReportingCoverage';

export function MyTimeEntries({
  organizationSlug,
  period,
  onMonthChange,
}: {
  organizationSlug: string;
  period: ReportingPeriod;
  onMonthChange: (month: string) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const [panel, setPanel] = useState<'new' | 'assistant' | TimeEntry | null>(null);
  const [addingCorrection, setAddingCorrection] = useState<'hours' | 'reallocation'>();
  const [savedAdjustmentMonth, setSavedAdjustmentMonth] = useState<string>();
  const [selected, setSelected] = useState(new Set<string>());
  const [outcome, setOutcome] = useState<
    'saved' | 'assistantDraftsSaved' | 'discardSucceeded' | 'submitSucceeded' | 'confirmSucceeded'
  >();
  const filters = useTimeEntryFilters({ organizationSlug, period, own: true });
  const selectionMutation = useChangeEntrySelection(organizationSlug, period.month);
  useUnsavedChanges(selectionMutation.isPending);
  useEffect(() => {
    if (savedAdjustmentMonth && savedAdjustmentMonth !== period.month)
      onMonthChange(savedAdjustmentMonth);
  }, [savedAdjustmentMonth, period.month, onMonthChange]);

  if (!period.personId) {
    return (
      <Card>
        <CardContent className="text-sm text-muted-foreground">
          {t(($) => $.noPersonnelProfile)}
        </CardContent>
      </Card>
    );
  }

  const submittable: TimeEntry[] = [];
  const confirmEntries: TimeEntry[] = [];
  for (const entry of filters.result.data?.entries ?? []) {
    const action = entrySelectionAction(entry, period.today, period.month);
    if (action === 'submit') submittable.push(entry);
    if (action === 'confirm' && selected.has(entry.id)) confirmEntries.push(entry);
  }
  const submitEntries = submittable.filter((entry) => selected.has(entry.id));

  function toggleSubmittable(checked: boolean) {
    setOutcome(undefined);
    selectionMutation.reset();
    setSelected((current) => {
      const next = new Set(current);
      for (const { id } of submittable) {
        if (checked) next.add(id);
        else next.delete(id);
      }
      return next;
    });
  }

  function changeSelection(entryId: string, checked: boolean) {
    setOutcome(undefined);
    selectionMutation.reset();
    setSelected((current) => {
      const next = new Set(current);
      if (checked) next.add(entryId);
      else next.delete(entryId);
      return next;
    });
  }

  function applySelection(entries: TimeEntry[], action: 'submit' | 'confirm') {
    setOutcome(undefined);
    selectionMutation.mutate(
      { entries, action },
      {
        onSuccess: () => {
          setSelected((current) => {
            const next = new Set(current);
            for (const entry of entries) next.delete(entry.id);
            return next;
          });
          setOutcome(action === 'submit' ? 'submitSucceeded' : 'confirmSucceeded');
        },
      },
    );
  }

  const entry = panel && typeof panel !== 'string' ? panel : undefined;
  const entryMonth =
    entry && (entry.adjustment?.reportingMonth ?? reportingMonthFor(entry.workDate));
  const outsideMonth = entryMonth !== undefined && entryMonth !== period.month;
  const canEdit =
    !period.closing &&
    (!entry ||
      (!outsideMonth &&
        !entry.isInClosedMonth &&
        !entry.absenceSource &&
        (entry.status === entryStatuses.draft || entry.status === entryStatuses.returned)));

  const linkId = entry?.reallocation?.id;
  const source = linkId ? period.entries.find((item) => item.id === linkId) : undefined;
  const destination = linkId
    ? period.entries.find((item) => item.id !== linkId && item.reallocation?.id === linkId)
    : undefined;
  const reallocationSource =
    addingCorrection === 'reallocation' ? entry : canEdit ? source : undefined;
  const adjustmentEntry =
    entry &&
    !entry.reallocation &&
    (addingCorrection === 'hours' || (canEdit && Boolean(entry.adjustment)))
      ? entry
      : undefined;
  const canAddAdjustment =
    entry?.isInClosedMonth &&
    entry.status === entryStatuses.approved &&
    !entry.adjustment &&
    !entry.absenceSource &&
    reportingMonthFor(entry.workDate) < reportingMonthFor(period.today);

  function closeCorrectionEditor() {
    if (addingCorrection) setAddingCorrection(undefined);
    else setPanel(null);
  }

  function correctionSaved(month: string) {
    setAddingCorrection(undefined);
    setPanel(null);
    setOutcome('saved');
    setSavedAdjustmentMonth(month);
  }

  function correctionDiscarded() {
    setPanel(null);
    setOutcome('discardSucceeded');
  }

  return (
    <Card size="sm" className="gap-3">
      <CardHeader>
        <CollectionToolbar className="justify-between">
          <h2 className="m-0 text-base font-semibold">{t(($) => $.entryList)}</h2>
          <div className="flex flex-wrap items-center gap-3">
            {submittable.length > 0 && (
              <label className="flex items-center gap-2 text-sm">
                <Checkbox
                  checked={submitEntries.length === submittable.length}
                  indeterminate={
                    submitEntries.length > 0 && submitEntries.length < submittable.length
                  }
                  disabled={selectionMutation.isPending}
                  onCheckedChange={toggleSubmittable}
                />
                {t(($) => $.selectSubmittableInView)}
              </label>
            )}
            {submitEntries.length + confirmEntries.length > 0 && (
              <TimeEntrySelectionSummary entries={[...submitEntries, ...confirmEntries]} />
            )}
            {submitEntries.length > 0 && (
              <Button
                variant="outline"
                disabled={selectionMutation.isPending}
                onClick={() => applySelection(submitEntries, 'submit')}
              >
                {t(($) => $.submitSelection)}
              </Button>
            )}
            {confirmEntries.length > 0 && (
              <Button
                variant="outline"
                disabled={selectionMutation.isPending}
                onClick={() => applySelection(confirmEntries, 'confirm')}
              >
                {t(($) => $.confirmSelection)}
              </Button>
            )}
            {!period.closing && (
              <>
                <Button
                  variant="outline"
                  disabled={selectionMutation.isPending}
                  onClick={() => {
                    setOutcome(undefined);
                    setPanel('assistant');
                  }}
                >
                  <SparklesIcon aria-hidden="true" />
                  {t(($) => $.draftTimeWithAi)}
                </Button>
                <Button
                  disabled={selectionMutation.isPending}
                  onClick={() => {
                    setOutcome(undefined);
                    setPanel('new');
                  }}
                >
                  <PlusIcon aria-hidden="true" />
                  {t(($) => $.newEntry)}
                </Button>
              </>
            )}
          </div>
        </CollectionToolbar>
      </CardHeader>
      <CardContent className="space-y-2">
        {period.closing && (
          <div role="status" className="rounded-md border bg-muted px-3 py-2 text-sm">
            <p className="m-0 font-medium">
              {t(($) => $.monthClosedOn, {
                date: new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(
                  new Date(period.closing.closedAt),
                ),
              })}
            </p>
            {Number(period.closing.provisionalLeaveHours) > 0 && (
              <p className="m-0 text-muted-foreground">
                {t(($) => $.closureProvisionalLeave, {
                  hours: formatNumber(Number(period.closing.provisionalLeaveHours), locale),
                })}
              </p>
            )}
          </div>
        )}
        {outcome === 'saved' ? (
          <SaveStatus state="saved" label={t(($) => $.saved)} />
        ) : outcome ? (
          <p className="m-0 text-sm text-muted-foreground" role="status">
            {t(($) => $[outcome])}
          </p>
        ) : null}
        <ErrorMessage error={selectionMutation.error} />
        <MyReportingCoverage
          organizationSlug={organizationSlug}
          period={filters.span === 'week' ? 'Week' : 'Month'}
          date={filters.span === 'week' ? filters.weekDate : period.month}
        />
        {filters.span === 'custom' && filters.result.hasUnmappedAbsence && (
          <p role="status" className="m-0 text-sm text-muted-foreground">
            {t(($) => $.unmappedAbsence)}
          </p>
        )}
        <TimeEntryFilters
          filters={filters}
          disabled={selectionMutation.isPending}
          onChange={() => {
            setSelected(new Set());
            selectionMutation.reset();
          }}
        />
        <QueryContent state={filters.result} loading={t(($) => $.monthLoading)}>
          {({ entries, unfiltered }) => (
            <>
              {entries.some(
                (item) => !item.adjustment && reportingMonthFor(item.workDate) !== period.month,
              ) && (
                <p className="m-0 text-xs text-muted-foreground">
                  {t(($) => $.otherReportingMonths)}
                </p>
              )}
              {!entries.length ? (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(
                    ($) =>
                      $[
                        unfiltered.length || filters.span !== 'month'
                          ? 'noMatchingEntries'
                          : 'noEntries'
                      ],
                  )}
                </p>
              ) : (
                <TimeEntryList
                  entries={entries}
                  selection={{
                    ids: selected,
                    busy: selectionMutation.isPending,
                    isSelectable: (entry) =>
                      Boolean(entrySelectionAction(entry, period.today, period.month)),
                    toggle: changeSelection,
                  }}
                  onOpen={(item) => {
                    if (selectionMutation.isPending) return;
                    setOutcome(undefined);
                    setPanel(item);
                  }}
                />
              )}
            </>
          )}
        </QueryContent>
        {panel === 'assistant' && !period.closing && (
          <TimeEntryDraftAssistant
            organizationSlug={organizationSlug}
            month={period.month}
            onClose={() => setPanel(null)}
            onApplied={() => {
              setPanel(null);
              setOutcome('assistantDraftsSaved');
            }}
          />
        )}
        {panel && panel !== 'assistant' && canEdit && !adjustmentEntry && !reallocationSource && (
          <TimeEntryEditor
            organizationSlug={organizationSlug}
            period={period}
            entry={entry}
            onClose={() => setPanel(null)}
            onSaved={() => {
              setPanel(null);
              setOutcome('saved');
            }}
            onDiscarded={() => {
              setPanel(null);
              setOutcome('discardSucceeded');
            }}
          />
        )}
        {reallocationSource && (
          <HoursReallocationEditor
            organizationSlug={organizationSlug}
            today={period.today}
            source={reallocationSource}
            destination={destination}
            onClose={closeCorrectionEditor}
            onSaved={correctionSaved}
            onDiscarded={correctionDiscarded}
          />
        )}
        {adjustmentEntry && !reallocationSource && (
          <HoursAdjustmentEditor
            organizationSlug={organizationSlug}
            today={period.today}
            entry={adjustmentEntry}
            onClose={closeCorrectionEditor}
            onSaved={correctionSaved}
            onDiscarded={correctionDiscarded}
          />
        )}
        {entry && !canEdit && !adjustmentEntry && !reallocationSource && (
          <RecordPanel
            title={t(($) => $[entry.reallocation ? 'linkedReallocation' : 'viewDetails'])}
            onClose={() => setPanel(null)}
          >
            <TimeEntryReviewRouting
              route={entry.reviewRoute}
              status={entry.status}
              awaitsReviewerDesignation={entry.awaitsReviewerDesignation}
            />
            <TimeEntryDetails
              entry={entry}
              counterpart={entry.id === source?.id ? destination : source}
            />
            {canAddAdjustment && (
              <div className="flex flex-wrap gap-2">
                <Button type="button" onClick={() => setAddingCorrection('hours')}>
                  {t(($) => $.addHoursAdjustment)}
                </Button>
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => setAddingCorrection('reallocation')}
                >
                  {t(($) => $.reallocateHours)}
                </Button>
              </div>
            )}
            {outsideMonth && entryMonth && (
              <Button type="button" variant="outline" onClick={() => onMonthChange(entryMonth)}>
                {t(($) => $.openReportingMonth)}
              </Button>
            )}
          </RecordPanel>
        )}
      </CardContent>
    </Card>
  );
}

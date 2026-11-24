import {
  TimeEntryHistory,
  entryStatuses,
  formatWorkDate,
  isReportingMonth,
  nextReportingMonth,
  reportingMonthFor,
  useSaveHoursAdjustment,
  type TimeEntry,
} from '@umbrine/time-reporting-work';
import { useForm, useSelector } from '@tanstack/react-form';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { DiscardTimeEntry } from './DiscardTimeEntry';

export function HoursAdjustmentEditor({
  organizationSlug,
  today,
  entry,
  onClose,
  onSaved,
  onDiscarded,
}: {
  organizationSlug: string;
  today: string;
  entry: TimeEntry;
  onClose: () => void;
  onSaved: (month: string) => void;
  onDiscarded: () => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const adjustment = entry.adjustment;
  const currentMonth = reportingMonthFor(today);
  const firstMonth = nextReportingMonth(reportingMonthFor(entry.workDate), 1);
  const save = useSaveHoursAdjustment(organizationSlug, entry);
  const form = useForm({
    defaultValues: {
      month: (adjustment?.reportingMonth ?? currentMonth).slice(0, 7),
      hours: adjustment ? String(entry.hours) : '',
      reason: adjustment?.reason ?? '',
    },
    onSubmit: async ({ value }) => {
      const month = reportingMonthFor(value.month);
      try {
        await save.mutateAsync({ month, hours: Number(value.hours), reason: value.reason.trim() });
        form.reset();
        onSaved(month);
      } catch {
        // Retain the correction details beside the request error.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);

  return (
    <RecordPanel
      title={t(($) => $[adjustment ? 'editHoursAdjustment' : 'addHoursAdjustment'])}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (!save.isPending) void form.handleSubmit();
        }}
      >
        <div className="space-y-1 rounded-md border border-border bg-muted px-3 py-2 text-sm">
          <p className="m-0 font-medium">{t(($) => $.adjustmentOriginal)}</p>
          <p className="m-0 wrap-break-word">
            {entry.projectName} · {entry.articleName} · {formatWorkDate(locale, entry.workDate)}
            {!adjustment && (
              <>
                {' '}
                · {t(($) => $.hoursAmount, { hours: formatNumber(Number(entry.hours), locale) })}
              </>
            )}
          </p>
        </div>
        <div className="grid items-start gap-3 sm:grid-cols-2">
          <form.Field
            name="month"
            validators={{
              onSubmit: ({ value }) => {
                const month = reportingMonthFor(value);
                return isReportingMonth(month) &&
                  firstMonth &&
                  month >= firstMonth &&
                  month <= currentMonth
                  ? undefined
                  : t(($) => $.adjustmentMonthInvalid);
              },
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.month)}
                type="month"
                min={firstMonth?.slice(0, 7)}
                max={currentMonth.slice(0, 7)}
                disabled={Boolean(adjustment) || save.isPending}
              />
            )}
          </form.Field>
          <form.Field
            name="hours"
            validators={{
              onSubmit: ({ value }) =>
                /^-?\d+(?:\.\d{1,2})?$/.test(value) &&
                Number(value) !== 0 &&
                Math.abs(Number(value)) <= 24
                  ? undefined
                  : t(($) => $.adjustmentHoursInvalid),
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.adjustmentHours)}
                description={t(($) => $.adjustmentHoursHint)}
                type="number"
                min="-24"
                max="24"
                step="0.01"
                disabled={save.isPending}
              />
            )}
          </form.Field>
        </div>
        <form.Field
          name="reason"
          validators={{
            onSubmit: ({ value }) =>
              value.trim() ? undefined : t(($) => $.adjustmentReasonRequired),
          }}
        >
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.adjustmentReason)}
              rows={3}
              maxLength={2000}
              disabled={save.isPending}
            />
          )}
        </form.Field>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.adjustmentEditorHint)}</p>
        <ErrorMessage error={save.error} />
        <div className="flex flex-wrap gap-2">
          <Button type="submit" disabled={!dirty || save.isPending}>
            {t(($) => $[entry.status === entryStatuses.returned ? 'saveCorrection' : 'saveDraft'])}
          </Button>
          {adjustment && entry.status === entryStatuses.draft && (
            <DiscardTimeEntry
              organizationSlug={organizationSlug}
              month={adjustment.reportingMonth}
              entry={entry}
              disabled={save.isPending}
              onDiscarded={onDiscarded}
            />
          )}
        </div>
        {adjustment && <TimeEntryHistory entry={entry} />}
      </form>
    </RecordPanel>
  );
}

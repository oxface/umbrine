import {
  TimeEntryHistory,
  entryStatuses,
  formatWorkDate,
  isReportingMonth,
  nextReportingMonth,
  reportingMonthFor,
  useReportingWorkOptions,
  useSaveWorkReallocation,
  type TimeEntry,
} from '@umbrine/time-reporting-work';
import { useForm, useSelector } from '@tanstack/react-form';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { DiscardTimeEntry } from './DiscardTimeEntry';

export function HoursReallocationEditor({
  organizationSlug,
  today,
  source,
  destination,
  onClose,
  onSaved,
  onDiscarded,
}: {
  organizationSlug: string;
  today: string;
  source: TimeEntry;
  destination?: TimeEntry;
  onClose: () => void;
  onSaved: (month: string) => void;
  onDiscarded: () => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const currentMonth = reportingMonthFor(today);
  const firstMonth = nextReportingMonth(reportingMonthFor(source.workDate), 1);
  const save = useSaveWorkReallocation(organizationSlug, source);
  const options = useReportingWorkOptions(organizationSlug, source.workDate);
  const form = useForm({
    defaultValues: {
      month: (source.adjustment?.reportingMonth ?? currentMonth).slice(0, 7),
      hours: destination ? String(destination.hours) : '',
      reason: source.adjustment?.reason ?? '',
      projectId: destination?.projectId ?? '',
      articleId: destination?.articleId ?? '',
    },
    onSubmit: async ({ value }) => {
      const month = reportingMonthFor(value.month);
      try {
        await save.mutateAsync({
          month,
          hours: Number(value.hours),
          reason: value.reason.trim(),
          projectId: value.projectId,
          articleId: value.articleId,
        });
        form.reset();
        onSaved(month);
      } catch {
        // Retain the proposed reallocation beside the request error.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);

  const projects = (options.data ?? [])
    .map((project) => ({
      ...project,
      articles: project.articles.filter(
        (article) => project.id !== source.projectId || article.id !== source.articleId,
      ),
    }))
    .filter((project) => project.articles.length > 0);
  const articles = projects.find((project) => project.id === values.projectId)?.articles ?? [];
  const canSave =
    dirty && articles.some((article) => article.id === values.articleId) && !save.isPending;

  return (
    <RecordPanel
      title={t(($) => $[destination ? 'editReallocation' : 'reallocateHours'])}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (canSave) void form.handleSubmit();
        }}
      >
        <div className="space-y-1 rounded-md border border-border bg-muted px-3 py-2 text-sm">
          <p className="m-0 font-medium">{t(($) => $.reallocationSource)}</p>
          <p className="m-0 wrap-break-word">
            {source.projectName} · {source.articleName} · {formatWorkDate(locale, source.workDate)}
            {!destination && (
              <>
                {' '}
                · {t(($) => $.hoursAmount, { hours: formatNumber(Number(source.hours), locale) })}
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
                disabled={Boolean(destination) || save.isPending}
              />
            )}
          </form.Field>
          <form.Field
            name="hours"
            validators={{
              onSubmit: ({ value }) =>
                /^\d+(?:\.\d{1,2})?$/.test(value) && Number(value) > 0 && Number(value) <= 24
                  ? undefined
                  : t(($) => $.hoursInvalid),
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.reallocationHours)}
                type="number"
                min="0.01"
                max="24"
                step="0.01"
                disabled={save.isPending}
              />
            )}
          </form.Field>
        </div>

        <QueryContent state={options} loading={t(($) => $.loadingWorkOptions)}>
          {() =>
            projects.length === 0 ? (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.noReallocationTargets)}
              </p>
            ) : (
              <div className="grid items-start gap-3 sm:grid-cols-2">
                <form.Field
                  name="projectId"
                  listeners={{
                    onChange: () => form.setFieldValue('articleId', ''),
                  }}
                >
                  {(field) => (
                    <FieldSelect
                      label={t(($) => $.reallocationProject)}
                      labelSize="sm"
                      value={field.state.value}
                      onChange={field.handleChange}
                      options={projects.map((project) => ({
                        value: project.id,
                        label: project.name,
                      }))}
                      disabled={save.isPending}
                    />
                  )}
                </form.Field>
                <form.Field name="articleId">
                  {(field) => (
                    <FieldSelect
                      label={t(($) => $.reallocationArticle)}
                      labelSize="sm"
                      key={values.projectId}
                      value={field.state.value}
                      onChange={field.handleChange}
                      options={articles.map((article) => ({
                        value: article.id,
                        label: article.name,
                      }))}
                      disabled={articles.length === 0 || save.isPending}
                    />
                  )}
                </form.Field>
              </div>
            )
          }
        </QueryContent>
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
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.reallocationReviewerNote)}</p>
        <ErrorMessage error={save.error} />
        <div className="flex flex-wrap gap-2">
          <Button type="submit" disabled={!canSave}>
            {t(($) => $[source.status === entryStatuses.returned ? 'saveCorrection' : 'saveDraft'])}
          </Button>
          {source.adjustment && source.status === entryStatuses.draft && (
            <DiscardTimeEntry
              organizationSlug={organizationSlug}
              month={source.adjustment.reportingMonth}
              entry={source}
              disabled={save.isPending}
              onDiscarded={onDiscarded}
            />
          )}
        </div>
        {destination && <TimeEntryHistory entry={source} />}
      </form>
    </RecordPanel>
  );
}

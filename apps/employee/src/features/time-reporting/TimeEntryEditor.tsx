import {
  TimeEntryHistory,
  entryStatuses,
  lastWorkDateInMonth,
  workDateInReportingMonth,
  useReportingWorkOptions,
  useSaveTimeEntry,
  type ReportingPeriod,
  type TimeEntry,
} from '@umbrine/time-reporting-work';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { DiscardTimeEntry } from './DiscardTimeEntry';
import { TimeEntryReviewRouting } from './TimeEntryReviewRouting';

export function TimeEntryEditor({
  organizationSlug,
  period,
  entry,
  onClose,
  onSaved,
  onDiscarded,
}: {
  organizationSlug: string;
  period: ReportingPeriod;
  entry?: TimeEntry;
  onClose: () => void;
  onSaved: () => void;
  onDiscarded: () => void;
}) {
  const { t } = useTranslation('timeReporting');
  const save = useSaveTimeEntry(organizationSlug, period.month, entry);
  const isReturned = entry?.status === entryStatuses.returned;
  const lastWorkDate = lastWorkDateInMonth(period.month);
  const form = useForm({
    defaultValues: {
      workDate: entry?.workDate ?? workDateInReportingMonth(period.month, period.today),
      projectId: entry?.projectId ?? '',
      articleId: entry?.articleId ?? '',
      hours: entry ? String(entry.hours) : '',
      isProvisional: entry?.isProvisional ?? false,
      clarification: '',
      workNote: isReturned ? '' : (entry?.history.at(-1)?.workNote ?? ''),
    },
    onSubmit: async ({ value: { clarification, workNote, ...work } }) => {
      try {
        await save.mutateAsync({
          ...work,
          hours: Number(work.hours),
          clarification: clarification.trim() || undefined,
          workNote: isReturned ? undefined : workNote.trim(),
        });
        form.reset();
        onSaved();
      } catch {
        // Preserve the proposed time entry beside the request error.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const options = useReportingWorkOptions(organizationSlug, values.workDate);
  const projects = options.data?.filter((candidate) => candidate.articles.length > 0) ?? [];
  const project = projects.find((candidate) => candidate.id === values.projectId);
  const article = project?.articles.find((candidate) => candidate.id === values.articleId);
  const submitAllowed = dirty && Boolean(article) && !options.isError && !save.isPending;
  useUnsavedChanges(dirty || save.isPending);

  return (
    <RecordPanel
      title={t(($) => $[entry ? 'editEntry' : 'newEntry'])}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (submitAllowed) void form.handleSubmit();
        }}
      >
        <div className="grid min-w-0 gap-4 sm:grid-cols-2">
          <form.Field
            name="workDate"
            validators={{
              onSubmit: ({ value }) => (value ? undefined : t(($) => $.dateRequired)),
            }}
            listeners={{
              onChange: () => {
                form.setFieldValue('projectId', '');
                form.setFieldValue('articleId', '');
              },
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.workDate)}
                type="date"
                min={period.month}
                max={lastWorkDate}
                disabled={save.isPending}
              />
            )}
          </form.Field>
          <form.Field
            name="hours"
            validators={{
              onSubmit: ({ value }) =>
                Number(value) > 0 && Number(value) <= 24 && /^\d+(?:\.\d{1,2})?$/.test(value)
                  ? undefined
                  : t(($) => $.hoursInvalid),
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.hours)}
                type="number"
                min="0.01"
                max="24"
                step="0.01"
                disabled={save.isPending}
              />
            )}
          </form.Field>
        </div>
        {values.workDate && (
          <QueryContent state={options} loading={t(($) => $.loadingWorkOptions)}>
            {() =>
              projects.length === 0 ? (
                <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noProjects)}</p>
              ) : (
                <>
                  <form.Field
                    name="projectId"
                    listeners={{
                      onChange: () => {
                        form.setFieldValue('articleId', '');
                        form.setFieldValue('workNote', '');
                      },
                    }}
                  >
                    {(field) => (
                      <FieldSelect
                        label={t(($) => $.project)}
                        value={field.state.value}
                        onChange={field.handleChange}
                        options={projects.map((choice) => ({
                          value: choice.id,
                          label: choice.name,
                        }))}
                        disabled={save.isPending}
                      />
                    )}
                  </form.Field>
                  <form.Field name="articleId">
                    {(field) => (
                      <FieldSelect
                        key={project?.id}
                        label={t(($) => $.article)}
                        value={field.state.value}
                        onChange={field.handleChange}
                        options={
                          project?.articles.map((choice) => ({
                            value: choice.id,
                            label: choice.name,
                          })) ?? []
                        }
                        disabled={!project || save.isPending}
                      />
                    )}
                  </form.Field>
                </>
              )
            }
          </QueryContent>
        )}
        <form.Field name="isProvisional">
          {(field) => (
            <label className="flex min-w-0 items-start gap-3 rounded-lg border border-border px-3 py-3">
              <Checkbox
                className="mt-0.5"
                checked={field.state.value}
                onCheckedChange={(checked) => field.handleChange(checked === true)}
                disabled={save.isPending}
              />
              <span className="space-y-1">
                <span className="block text-sm font-medium">{t(($) => $.estimatedWork)}</span>
                <span className="block text-xs text-muted-foreground">
                  {t(($) => $.estimatedWorkHelp)}
                </span>
              </span>
            </label>
          )}
        </form.Field>
        {isReturned ? (
          <form.Field name="clarification">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.clarification)}
                description={t(($) => $.clarificationHelp)}
                rows={3}
                maxLength={2000}
                disabled={save.isPending}
              />
            )}
          </form.Field>
        ) : (
          <form.Field name="workNote">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.workNote)}
                description={t(($) => $.workNoteHelp)}
                rows={3}
                maxLength={500}
                disabled={!project || save.isPending}
              />
            )}
          </form.Field>
        )}
        <TimeEntryReviewRouting
          route={project?.reviewRoute}
          status={entry?.status}
          awaitsReviewerDesignation={entry?.awaitsReviewerDesignation}
        />
        <ErrorMessage error={save.error} />
        <div className="flex flex-wrap items-center gap-3">
          <Button type="submit" disabled={!submitAllowed}>
            {t(($) => $[isReturned ? 'saveCorrection' : 'saveDraft'])}
          </Button>
          {entry?.status === entryStatuses.draft && (
            <DiscardTimeEntry
              entry={entry}
              organizationSlug={organizationSlug}
              month={period.month}
              disabled={save.isPending}
              onDiscarded={onDiscarded}
            />
          )}
        </div>
      </form>
      {entry && <TimeEntryHistory entry={entry} />}
    </RecordPanel>
  );
}

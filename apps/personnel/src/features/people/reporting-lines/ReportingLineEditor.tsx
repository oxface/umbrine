import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { reportingLinesApi, type ReportingPeriod, type ReportingWorkspace } from './api';
import { includesDay } from './reporting-period';

type Version = ReportingWorkspace['version'];
export type ReportingLineAction =
  | { kind: 'record'; version: Version }
  | { kind: 'end' | 'cancel'; version: Version; period: ReportingPeriod };

export function ReportingLineEditor({
  organizationSlug,
  personSlug,
  workspace,
  action,
  formatDay,
  onSaved,
  onClose,
  onConflict,
}: {
  organizationSlug: string;
  personSlug: string;
  workspace: ReportingWorkspace;
  action: ReportingLineAction;
  formatDay: (value: string) => string;
  onSaved: (next: ReportingWorkspace) => Promise<void>;
  onClose: () => void;
  onConflict: () => Promise<void>;
}) {
  const { t } = useTranslation('personnel');
  const path = { organizationSlug, personSlug };
  const recording = action.kind === 'record';
  const cancelling = action.kind === 'cancel';
  const initialValues = {
    managerId: '',
    startsOn: workspace.today,
    endsOn:
      action.kind === 'end' && action.period.endsOn !== workspace.today ? workspace.today : '',
  };
  const save = useMutation({
    mutationFn: (value: typeof initialValues) => {
      const expectedVersion = action.version;
      if (action.kind === 'record')
        return reportingLinesApi.record(path, {
          managerId: value.managerId,
          startsOn: value.startsOn,
          endsOn: value.endsOn || null,
          expectedVersion,
        });
      if (action.kind === 'end')
        return reportingLinesApi.end(path, action.period.id, {
          endsOn: value.endsOn,
          expectedVersion,
        });

      return reportingLinesApi.cancel(path, action.period.id, { expectedVersion });
    },
    onSuccess: onSaved,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return onConflict();
    },
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: initialValues,
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
      } catch {
        // Keep input available for correction.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);
  const ready = recording ? values.managerId && values.startsOn : cancelling || values.endsOn;
  const previous =
    recording && values.managerId
      ? workspace.periods.find(
          (period) =>
            period.manager.id !== values.managerId &&
            period.startsOn < values.startsOn &&
            includesDay(period, values.startsOn),
        )
      : undefined;

  return (
    <RecordPanel
      title={t(
        ($) =>
          $[
            recording
              ? 'reportingLines.record'
              : cancelling
                ? 'reportingLines.cancelPeriod'
                : 'reportingLines.end'
          ],
      )}
      busy={save.isPending}
      onClose={onClose}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (ready && !save.isPending) void form.handleSubmit();
        }}
      >
        {recording ? (
          <form.Field name="managerId">
            {(field) => (
              <FieldSelect
                label={t(($) => $['reportingLines.manager'])}
                labelSize="sm"
                value={field.state.value}
                options={workspace.eligibleManagers.map(({ id, displayName, slug }) => ({
                  value: id,
                  label: t(($) => $['reportingLines.candidate'], {
                    name: displayName,
                    address: slug,
                  }),
                }))}
                onChange={field.handleChange}
                emptyText={t(($) => $['reportingLines.noManagers'])}
                disabled={save.isPending}
              />
            )}
          </form.Field>
        ) : (
          <p className="m-0 text-sm">
            {cancelling
              ? t(($) => $['reportingLines.cancelDescription'], {
                  name: action.period.manager.displayName,
                  date: formatDay(action.period.startsOn),
                })
              : action.period.manager.displayName}
          </p>
        )}
        {!cancelling && (
          <div className="grid gap-4 sm:grid-cols-2">
            {recording && (
              <form.Field name="startsOn">
                {(field) => (
                  <FormTextField
                    field={field}
                    type="date"
                    label={t(($) => $['affiliations.firstDay'])}
                    disabled={save.isPending}
                  />
                )}
              </form.Field>
            )}
            <form.Field name="endsOn">
              {(field) => (
                <FormTextField
                  field={field}
                  type="date"
                  label={t(
                    ($) => $[recording ? 'affiliations.optionalLastDay' : 'affiliations.lastDay'],
                  )}
                  min={recording ? values.startsOn : action.period.startsOn}
                  max={recording ? undefined : (action.period.endsOn ?? undefined)}
                  disabled={save.isPending}
                />
              )}
            </form.Field>
          </div>
        )}
        {previous && (
          <p className="m-0 rounded-md border bg-muted/40 p-3 text-sm">
            {t(($) => $['reportingLines.handover'], { name: previous.manager.displayName })}
          </p>
        )}
        <ErrorMessage error={save.error} />
        <div className="flex flex-wrap gap-2">
          <Button
            type="submit"
            variant={cancelling ? 'destructive' : 'default'}
            disabled={!ready || save.isPending}
          >
            {t(($) => $[cancelling ? 'reportingLines.cancelPeriod' : 'reportingLines.save'])}
          </Button>
          <Button type="button" variant="outline" onClick={onClose} disabled={save.isPending}>
            {t(($) => $['affiliations.discard'])}
          </Button>
        </div>
      </form>
    </RecordPanel>
  );
}

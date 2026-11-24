import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  affiliationsApi,
  type AffiliationKind,
  type AffiliationPeriod,
  type AffiliationWorkspace,
} from './api';
import { definitionLabel, definitionType, includesDay } from './presentation';

type Version = AffiliationWorkspace['version'];
export type AffiliationAction =
  | { kind: 'record'; version: Version }
  | { kind: 'end' | 'cancel'; version: Version; period: AffiliationPeriod };

export function AffiliationEditor({
  organizationSlug,
  personSlug,
  workspace,
  action,
  formatDay,
  onSaved,
  onClose,
}: {
  organizationSlug: string;
  personSlug: string;
  workspace: AffiliationWorkspace;
  action: AffiliationAction;
  formatDay: (value: string) => string;
  onSaved: (data: AffiliationWorkspace) => Promise<void>;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const path = { organizationSlug, personSlug };
  const recording = action.kind === 'record';
  const cancelling = action.kind === 'cancel';
  const initialValues: {
    kind: AffiliationKind;
    definitionId: string;
    startsOn: string;
    endsOn: string;
  } = {
    kind: 'Unit',
    definitionId: '',
    startsOn: workspace.today,
    endsOn:
      action.kind === 'end' && action.period.endsOn !== workspace.today ? workspace.today : '',
  };
  const save = useMutation({
    mutationFn: (value: typeof initialValues) => {
      const expectedVersion = action.version;
      if (action.kind === 'record')
        return affiliationsApi.record(path, {
          definitionId: value.definitionId,
          startsOn: value.startsOn,
          endsOn: value.endsOn || null,
          expectedVersion,
        });
      if (action.kind === 'end')
        return affiliationsApi.end(path, action.period.id, {
          endsOn: value.endsOn,
          expectedVersion,
        });

      return affiliationsApi.cancel(path, action.period.id, { expectedVersion });
    },
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: initialValues,
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
      } catch {
        // Keep the input available for correction.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const values = useSelector(form.store, (state) => state.values);
  useUnsavedChanges(dirty || save.isPending);
  const ready = recording ? values.definitionId && values.startsOn : cancelling || values.endsOn;
  const options = workspace.definitions
    .filter((item) => item.kind === values.kind && !item.isArchived)
    .map((item) => {
      const name = definitionLabel(item, t);
      return {
        value: item.id,
        label:
          item.kind === 'Unit'
            ? t(($) => $['affiliations.unitOption'], { name, type: definitionType(item, t) })
            : name,
      };
    });
  const previous =
    recording && values.definitionId
      ? workspace.periods.find(
          (period) =>
            period.kind === values.kind &&
            period.startsOn < values.startsOn &&
            period.definitionId !== values.definitionId &&
            includesDay(period, values.startsOn),
        )
      : undefined;
  const previousName =
    previous && workspace.definitions.find((item) => item.id === previous.definitionId)?.name;
  const definition = recording
    ? undefined
    : workspace.definitions.find((item) => item.id === action.period.definitionId);
  const name = definition ? definitionLabel(definition, t) : '';

  return (
    <RecordPanel
      title={t(
        ($) =>
          $[
            recording
              ? 'affiliations.record'
              : cancelling
                ? 'affiliations.cancelPeriod'
                : 'affiliations.end'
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
          <>
            <form.Field name="kind">
              {(field) => (
                <FieldSelect
                  label={t(($) => $['affiliations.kind'])}
                  labelSize="sm"
                  value={field.state.value}
                  options={[
                    { value: 'Unit', label: t(($) => $['affiliations.unit']) },
                    { value: 'Location', label: t(($) => $['affiliations.location']) },
                  ]}
                  onChange={(value) => {
                    if (value === 'Unit' || value === 'Location') {
                      field.handleChange(value);
                      form.setFieldValue('definitionId', '');
                    }
                  }}
                  disabled={save.isPending}
                />
              )}
            </form.Field>
            <form.Field name="definitionId">
              {(field) => (
                <FieldSelect
                  key={values.kind}
                  label={t(
                    ($) =>
                      $[values.kind === 'Unit' ? 'affiliations.unit' : 'affiliations.location'],
                  )}
                  labelSize="sm"
                  value={field.state.value}
                  options={options}
                  onChange={field.handleChange}
                  emptyText={t(($) => $['affiliations.emptyOptions'])}
                  disabled={save.isPending}
                />
              )}
            </form.Field>
          </>
        ) : (
          <p className="m-0 text-sm">
            {cancelling
              ? t(($) => $['affiliations.cancelDescription'], {
                  name,
                  date: formatDay(action.period.startsOn),
                })
              : name}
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
        {previousName && (
          <p className="m-0 rounded-md border bg-muted/40 p-3 text-sm">
            {t(($) => $['affiliations.transfer'], { name: previousName })}
          </p>
        )}
        <ErrorMessage error={save.error} />
        <div className="flex gap-2">
          <Button
            type="submit"
            variant={cancelling ? 'destructive' : 'default'}
            disabled={!ready || save.isPending}
          >
            {t(($) => $[cancelling ? 'affiliations.cancelPeriod' : 'affiliations.save'])}
          </Button>
          <Button type="button" variant="outline" onClick={onClose} disabled={save.isPending}>
            {t(($) => $['affiliations.discard'])}
          </Button>
        </div>
      </form>
    </RecordPanel>
  );
}

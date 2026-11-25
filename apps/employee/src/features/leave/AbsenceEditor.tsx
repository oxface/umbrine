import { useForm, useSelector } from '@tanstack/react-form';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { leaveApi, type AbsenceDetail, type AbsencePeriod } from './api';
import { LeavePeopleFields } from './LeavePeopleFields';
import {
  useLeaveApproverSuggestions,
  useLeaveMutation,
  useLeaveOptions,
} from './useLeaveWorkspace';

const maxDescriptionLength = 1000;

type EditorMode = 'requestLeave' | 'reportSickness' | 'correctSickness';
type EditorValues = {
  startOn: string;
  endOn: string;
  quantity: string;
  hours: string;
  payment: string;
  approverUserIds: string[];
  coveringUserId: string;
  description: string;
};
type EditorError = 'needApprover' | 'needCoverer' | 'selectedAbsent' | undefined;

function periodFrom(values: EditorValues): AbsencePeriod {
  return values.quantity === 'hourly'
    ? { startOn: values.startOn, endOn: values.startOn, hours: Number(values.hours) }
    : { startOn: values.startOn, endOn: values.endOn || null, hours: null };
}

export function AbsenceEditor({
  organizationSlug,
  personSlug,
  today,
  mode,
  source,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  personSlug: string;
  today: string;
  mode: EditorMode;
  source?: AbsenceDetail;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation('leave');
  const leave = mode === 'requestLeave';
  const [expectedVersion] = useState(source?.version);
  const stale = source?.version !== expectedVersion;
  const [selectionError, setSelectionError] = useState<EditorError>();
  const options = useLeaveOptions(organizationSlug, leave);
  const save = useLeaveMutation(organizationSlug, (value: EditorValues) => {
    const period = periodFrom(value);
    const isPaid = value.payment === 'paid';
    if (source && expectedVersion !== undefined) {
      return leaveApi.correctSickness(organizationSlug, source.id, {
        period,
        isPaid,
        expectedVersion,
      });
    }

    return leave
      ? leaveApi.requestLeave(organizationSlug, personSlug, {
          period,
          isPaid,
          approverUserIds: value.approverUserIds,
          coveringUserId: value.coveringUserId,
          description: value.description.trim() || null,
        })
      : leaveApi.reportSickness(organizationSlug, personSlug, { period, isPaid });
  });
  const defaultValues: EditorValues = {
    startOn: source?.period.startOn ?? today,
    endOn: source?.period.endOn ?? (leave ? today : ''),
    quantity: source?.period.hours == null ? 'fullDays' : 'hourly',
    hours: source?.period.hours?.toString() ?? '',
    payment: source?.isPaid === false ? 'unpaid' : 'paid',
    approverUserIds: [],
    coveringUserId: '',
    description: '',
  };
  const form = useForm({
    defaultValues,
    onSubmit: async ({ value }) => {
      if (leave) {
        if (value.approverUserIds.length === 0) {
          setSelectionError('needApprover');
          return;
        }

        if (!value.coveringUserId) {
          setSelectionError('needCoverer');
          return;
        }

        if (
          !options.data ||
          !value.approverUserIds.every((id) =>
            options.data?.approvers.some((person) => person.userId === id),
          ) ||
          !options.data.coverers.some((person) => person.userId === value.coveringUserId)
        ) {
          setSelectionError('selectedAbsent');
          return;
        }
      }

      try {
        await save.mutateAsync(value);
        form.reset();
        onSaved();
      } catch {
        // Keep the current form beside the request error.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const hourly = values.quantity === 'hourly';
  const suggestions = useLeaveApproverSuggestions(
    organizationSlug,
    values.startOn,
    hourly ? values.startOn : values.endOn,
    leave,
  );
  const blocked = save.isPending || stale;
  useUnsavedChanges(dirty || save.isPending);

  return (
    <RecordPanel title={t(($) => $[mode])} busy={save.isPending} onClose={onClose}>
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (!blocked) void form.handleSubmit();
        }}
      >
        <div className="grid items-start gap-4 sm:grid-cols-2">
          <form.Field name="quantity">
            {(field) => (
              <FieldSelect
                label={t(($) => $.quantity)}
                value={field.state.value}
                onChange={field.handleChange}
                options={[
                  { value: 'fullDays', label: t(($) => $.fullDays) },
                  { value: 'hourly', label: t(($) => $.hourly) },
                ]}
                disabled={blocked}
              />
            )}
          </form.Field>
          <form.Field name="payment">
            {(field) => (
              <FieldSelect
                label={t(($) => $.payment)}
                value={field.state.value}
                onChange={field.handleChange}
                options={[
                  { value: 'paid', label: t(($) => $.paid) },
                  { value: 'unpaid', label: t(($) => $.unpaid) },
                ]}
                disabled={blocked}
              />
            )}
          </form.Field>
          <form.Field
            name="startOn"
            validators={{ onSubmit: ({ value }) => (value ? undefined : t(($) => $.invalidStart)) }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.startDate)}
                type="date"
                disabled={blocked}
              />
            )}
          </form.Field>
          {hourly ? (
            <form.Field
              name="hours"
              validators={{
                onSubmit: ({ value }) =>
                  /^\d+(?:\.\d{1,2})?$/.test(value) && Number(value) > 0 && Number(value) <= 24
                    ? undefined
                    : t(($) => $.invalidHours),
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
                  disabled={blocked}
                />
              )}
            </form.Field>
          ) : (
            <form.Field
              name="endOn"
              validators={{
                onSubmit: ({ value }) =>
                  (!value && !leave) || (value && value >= values.startOn)
                    ? undefined
                    : t(($) => $.invalidEnd),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $[leave ? 'endDate' : 'optionalEndDate'])}
                  type="date"
                  min={values.startOn}
                  disabled={blocked}
                />
              )}
            </form.Field>
          )}
        </div>
        {leave && (
          <form.Field name="description">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.descriptionOptional)}
                description={t(($) => $.descriptionHelp)}
                maxLength={maxDescriptionLength}
                rows={4}
                disabled={blocked}
              />
            )}
          </form.Field>
        )}
        {leave && (
          <QueryContent state={options} loading={t(($) => $.loadingChoices)}>
            {(data) => (
              <LeavePeopleFields
                options={data}
                suggestions={suggestions.data ?? []}
                suggestionsUnavailable={suggestions.isError}
                approverUserIds={values.approverUserIds}
                coveringUserId={values.coveringUserId}
                onApproversChange={(ids) => {
                  form.setFieldValue('approverUserIds', ids);
                  setSelectionError(undefined);
                }}
                onCovererChange={(id) => {
                  form.setFieldValue('coveringUserId', id);
                  setSelectionError(undefined);
                }}
                disabled={blocked}
              />
            )}
          </QueryContent>
        )}
        {selectionError && (
          <p role="alert" className="m-0 text-sm text-destructive">
            {t(($) => $[selectionError])}
          </p>
        )}
        {stale && (
          <p role="alert" className="m-0 text-sm text-destructive">
            {t(($) => $.stale)}
          </p>
        )}
        <ErrorMessage error={save.error} />
        <Button
          className="justify-self-start"
          type="submit"
          disabled={blocked || (leave && (!options.data || options.isError))}
        >
          {t(($) => $[source ? 'saveCorrection' : mode])}
        </Button>
      </form>
    </RecordPanel>
  );
}

import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import {
  isWorkDate,
  useReportingWorkOptions,
  useRequestAdvanceOvertime,
} from '@umbrine/time-reporting-work';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function AdvanceOvertimeEditor({
  organizationSlug,
  initialDate,
  today,
  onClose,
  onRequested,
}: {
  organizationSlug: string;
  initialDate: string;
  today: string;
  onClose: () => void;
  onRequested: (workDate: string) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const [requestId] = useState(() => crypto.randomUUID());
  const request = useRequestAdvanceOvertime(organizationSlug, requestId);
  const form = useForm({
    defaultValues: { workDate: initialDate, projectId: '', hours: '', description: '' },
    validators: {
      onSubmit: ({ value }) => {
        if (!isWorkDate(value.workDate) || value.workDate < today)
          return t(($) => $.advanceOvertimeInvalidDate);

        const hours = Number(value.hours);
        if (
          !Number.isFinite(hours) ||
          hours <= 0 ||
          hours > 24 ||
          Math.round(hours * 100) / 100 !== hours
        )
          return t(($) => $.advanceOvertimeInvalidHours);

        return undefined;
      },
    },
    onSubmit: async ({ value }) => {
      try {
        await request.mutateAsync({
          projectId: value.projectId,
          workDate: value.workDate,
          hours: Number(value.hours),
          description: value.description.trim() || null,
        });
        form.reset();
        onRequested(value.workDate);
      } catch {
        // Keep the request and its identity available for retry.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const validation = useSelector(form.store, (state) => state.errorMap.onSubmit);
  const validDate = isWorkDate(values.workDate) && values.workDate >= today;
  const projects = useReportingWorkOptions(organizationSlug, validDate ? values.workDate : '');
  const project = projects.data?.find((item) => item.id === values.projectId);
  useUnsavedChanges(dirty || request.isPending);

  return (
    <RecordPanel
      title={t(($) => $.requestPlannedOvertime)}
      onClose={onClose}
      busy={request.isPending}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (project && !projects.isError && !request.isPending) void form.handleSubmit();
        }}
      >
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.advanceOvertimeHelp)}</p>
        <form.Field
          name="workDate"
          listeners={{ onChange: () => form.setFieldValue('projectId', '') }}
        >
          {(field) => (
            <FormTextField
              field={field}
              type="date"
              min={today}
              max="9999-12-31"
              label={t(($) => $.plannedWorkDate)}
              disabled={request.isPending}
            />
          )}
        </form.Field>
        <form.Field name="projectId">
          {(field) => (
            <FieldSelect
              label={t(($) => $.project)}
              labelSize="sm"
              options={(projects.data ?? []).map((item) => ({ value: item.id, label: item.name }))}
              value={field.state.value}
              onChange={field.handleChange}
              disabled={request.isPending || !validDate || !projects.isSuccess}
              emptyText={t(($) => $.advanceOvertimeNoProjects)}
            />
          )}
        </form.Field>
        {!validDate && (
          <p role="alert" className="m-0 text-sm text-destructive">
            {t(($) => $.advanceOvertimeInvalidDate)}
          </p>
        )}
        <form.Field name="hours">
          {(field) => (
            <FormTextField
              field={field}
              type="number"
              min="0.01"
              max="24"
              step="0.01"
              label={t(($) => $.overtimeHours)}
              disabled={request.isPending}
            />
          )}
        </form.Field>
        <form.Field name="description">
          {(field) => (
            <FormTextField
              field={field}
              rows={3}
              maxLength={2000}
              label={t(($) => $.overtimeRequestNote)}
              disabled={request.isPending}
            />
          )}
        </form.Field>
        {validation && (
          <p role="alert" className="m-0 text-sm text-destructive">
            {validation}
          </p>
        )}
        <ErrorMessage error={request.error ?? projects.error} />
        <Button
          type="submit"
          className="w-fit"
          disabled={!project || projects.isError || request.isPending}
        >
          {t(($) => $.sendOvertimeRequest)}
        </Button>
      </form>
    </RecordPanel>
  );
}

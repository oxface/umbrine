import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import {
  formatWorkDate,
  useRequestActualOvertime,
  type ActualOvertimeCandidate,
} from '@umbrine/time-reporting-work';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function ActualOvertimeEditor({
  organizationSlug,
  candidates,
  onClose,
  onRequested,
}: {
  organizationSlug: string;
  candidates: ActualOvertimeCandidate[];
  onClose: () => void;
  onRequested: () => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const [requestId] = useState(() => crypto.randomUUID());
  const request = useRequestActualOvertime(organizationSlug, requestId);
  const form = useForm({
    defaultValues: { entryId: '', hours: '', description: '' },
    validators: {
      onSubmit: ({ value }) => {
        const entry = candidates.find((item) => item.entryId === value.entryId);
        if (!entry) return t(($) => $.selectOvertimeEntry);

        const hours = Number(value.hours);
        if (
          !Number.isFinite(hours) ||
          hours <= 0 ||
          hours > Number(entry.availableHours) ||
          Math.round(hours * 100) / 100 !== hours
        )
          return t(($) => $.overtimeHoursInvalid);

        return undefined;
      },
    },
    onSubmit: async ({ value }) => {
      const entry = candidates.find((item) => item.entryId === value.entryId);
      if (!entry) return;

      try {
        await request.mutateAsync({
          entryId: entry.entryId,
          expectedEntryVersion: entry.entryVersion,
          hours: Number(value.hours),
          description: value.description.trim() || null,
        });
        form.reset();
        onRequested();
      } catch {
        // Keep the request and its identity available for retry.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const validation = useSelector(form.store, (state) => state.errorMap.onSubmit);
  useUnsavedChanges(dirty || request.isPending);
  const options = candidates.map((entry) => ({
    value: entry.entryId,
    label: t(($) => $.overtimeChoice, {
      date: formatWorkDate(locale, entry.workDate),
      project: entry.projectName,
      article: entry.articleName,
      hours: formatNumber(Number(entry.availableHours), locale),
    }),
  }));

  return (
    <RecordPanel title={t(($) => $.requestOvertime)} onClose={onClose} busy={request.isPending}>
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field name="entryId">
          {(field) => (
            <FieldSelect
              label={t(($) => $.overtimeEntry)}
              labelSize="sm"
              options={options}
              value={field.state.value}
              onChange={field.handleChange}
              disabled={request.isPending}
            />
          )}
        </form.Field>
        <form.Field name="hours">
          {(field) => (
            <FormTextField
              field={field}
              type="number"
              min="0.01"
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
        <ErrorMessage error={request.error} />
        <Button type="submit" className="w-fit" disabled={request.isPending}>
          {t(($) => $.sendOvertimeRequest)}
        </Button>
      </form>
    </RecordPanel>
  );
}

import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { reviewScheduleApi, type RecurrenceSettings } from './api';
import {
  CareerLevelCadenceFields,
  validCadenceTiming,
  type CareerRuleFields,
} from './CareerLevelCadenceFields';

export function RecurrenceSettingsPanel({
  organizationSlug,
  settings,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  settings: RecurrenceSettings;
  onClose: () => void;
  onSaved: (settings: RecurrenceSettings) => Promise<void>;
}) {
  const { t } = useTranslation('performanceReviews');
  const [expectedVersion] = useState(settings.version);
  const save = useMutation({
    mutationFn: (fields: {
      enabled: boolean;
      interval: string;
      lead: string;
      rules: CareerRuleFields[];
    }) =>
      reviewScheduleApi.saveSettings(organizationSlug, {
        enabled: fields.enabled,
        intervalMonths: Number(fields.interval),
        preparationLeadMonths: Number(fields.lead),
        expectedVersion,
        careerLevels: fields.rules.map((rule) => ({
          careerLevel: rule.careerLevel.trim(),
          enabled: rule.enabled,
          intervalMonths: rule.enabled ? Number(rule.interval) : 12,
          preparationLeadMonths: rule.enabled ? Number(rule.lead) : 1,
        })),
      }),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: {
      enabled: settings.enabled,
      interval: String(settings.intervalMonths),
      lead: String(settings.preparationLeadMonths),
      rules: settings.careerLevels.map((rule) => ({
        id: rule.careerLevel,
        careerLevel: rule.careerLevel,
        enabled: rule.enabled,
        interval: String(rule.intervalMonths),
        lead: String(rule.preparationLeadMonths),
      })),
    },
    onSubmit: ({ value }) => save.mutateAsync(value).catch(() => undefined),
  });
  const { values, isDirty } = useSelector(form.store, (state) => ({
    values: state.values,
    isDirty: state.isDirty,
  }));
  const names = values.rules.map((rule) => rule.careerLevel.trim().toLowerCase());
  const valid =
    validCadenceTiming(values.interval, values.lead) &&
    names.every(Boolean) &&
    new Set(names).size === names.length &&
    values.rules.every((rule) => !rule.enabled || validCadenceTiming(rule.interval, rule.lead));
  useUnsavedChanges(isDirty && !save.isSuccess);

  return (
    <RecordPanel
      title={t(($) => $.recurrenceSettings)}
      description={t(($) => $.recurrenceSettingsHelp)}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="grid gap-5"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <label className="flex items-center gap-2 text-sm font-medium">
          <Checkbox
            checked={values.enabled}
            onCheckedChange={(checked) => form.setFieldValue('enabled', checked === true)}
            disabled={save.isPending}
          />
          {t(($) => $.enableRecurrence)}
        </label>
        <div className="grid gap-4 sm:grid-cols-2">
          <form.Field name="interval">
            {(field) => (
              <FormTextField
                field={field}
                type="number"
                min="1"
                max="120"
                step="1"
                label={t(($) => $.reviewIntervalMonths)}
                disabled={save.isPending}
              />
            )}
          </form.Field>
          <form.Field name="lead">
            {(field) => (
              <FormTextField
                field={field}
                type="number"
                min="0"
                max={values.interval}
                step="1"
                label={t(($) => $.preparationLeadMonths)}
                disabled={save.isPending}
              />
            )}
          </form.Field>
        </div>
        <CareerLevelCadenceFields
          rules={values.rules}
          onChange={(rules) => form.setFieldValue('rules', rules)}
          disabled={save.isPending}
        />
        <ErrorMessage error={save.error} />
        <Button
          className="justify-self-start"
          type="submit"
          disabled={!valid || !isDirty || save.isPending}
        >
          {t(($) => $.saveRecurrenceSettings)}
        </Button>
      </form>
    </RecordPanel>
  );
}

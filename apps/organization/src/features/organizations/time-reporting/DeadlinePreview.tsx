import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { formatWorkDate, isWorkDate, ReportingDeadlineTime } from '@umbrine/time-reporting-work';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import { reportingSettingsApi } from './api';
import {
  deadlineRules,
  type DeadlinePeriod,
  type ReportingDeadlineFields,
} from './reporting-deadlines';

export function DeadlinePreview({
  organizationSlug,
  value,
  disabled,
}: {
  organizationSlug: string;
  value: ReportingDeadlineFields;
  disabled: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const [period, setPeriod] = useState<DeadlinePeriod>('Month');
  const [date, setDate] = useState('');
  const rules = deadlineRules(value);
  const input = rules && { period, date: date || null, deadlines: rules };
  const preview = useMutation({
    mutationFn: (body: NonNullable<typeof input>) =>
      reportingSettingsApi.preview(organizationSlug, body),
    meta: { errorDisplay: 'inline' },
  });
  const matchesInput = input && JSON.stringify(input) === JSON.stringify(preview.variables);
  const result = matchesInput ? preview.data : undefined;
  const busy = disabled || preview.isPending;

  return (
    <fieldset disabled={busy} className="grid gap-3">
      <legend className="mb-2 text-sm font-semibold">{t(($) => $.deadlinePreview)}</legend>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $.deadlinePreviewDescription)}</p>
      <div className="flex flex-wrap items-end gap-3">
        <FieldSelect
          label={t(($) => $.deadlinePreviewPeriod)}
          value={period}
          options={[
            { value: 'Month', label: t(($) => $.month) },
            { value: 'Week', label: t(($) => $.week) },
          ]}
          disabled={busy}
          onChange={(next) => {
            if (next === 'Week' || next === 'Month') setPeriod(next);
          }}
        />
        <TextField
          label={t(($) => $.deadlinePreviewDate)}
          type="date"
          min="0001-01-01"
          max="9999-12-31"
          value={date}
          onChange={setDate}
        />
        <Button
          type="button"
          variant="outline"
          disabled={busy || !input || Boolean(date && !isWorkDate(date))}
          onClick={() => input && preview.mutate(input)}
        >
          {t(($) => $.previewDeadline)}
        </Button>
      </div>
      {result && (
        <div
          role="status"
          className="flex flex-wrap gap-x-3 gap-y-1 rounded-md border bg-muted px-3 py-2 text-sm"
        >
          <span>
            {formatWorkDate(locale, result.startsOn)} – {formatWorkDate(locale, result.endsOn)}
          </span>
          {result.deadline ? (
            <ReportingDeadlineTime deadline={result.deadline} />
          ) : (
            t(($) => $.noDeadlineForPeriod)
          )}
        </div>
      )}
      {matchesInput && <ErrorMessage error={preview.error} />}
    </fieldset>
  );
}

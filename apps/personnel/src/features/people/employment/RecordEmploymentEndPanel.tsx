import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { employmentApi, type EmploymentPeriod } from './api';
import { DepartureReasonField, type DepartureReason } from './DepartureReasonField';

export function RecordEmploymentEndPanel({
  period,
  path,
  onClose,
  onSaved,
}: {
  period: EmploymentPeriod;
  path: Parameters<typeof employmentApi.recordEnd>[0];
  onClose: () => void;
  onSaved: (workspace: Awaited<ReturnType<typeof employmentApi.recordEnd>>) => Promise<void>;
}) {
  const { t } = useTranslation('personnel');
  const record = useMutation({
    mutationFn: (body: Parameters<typeof employmentApi.recordEnd>[2]) =>
      employmentApi.recordEnd(path, period.id, body),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { endOn: '', departureReason: null as DepartureReason | null, note: '' },
    onSubmit: async ({ value }) => {
      if (!value.departureReason) return;
      try {
        await record.mutateAsync({
          endOn: value.endOn,
          departureReason: value.departureReason,
          note: value.note.trim() || null,
        });
      } catch {
        // Keep the date and reason available when the record could not be saved.
      }
    },
  });
  const { endOn, departureReason, note } = useSelector(form.store, (state) => state.values);
  const ready = endOn >= period.startOn && departureReason !== null && !record.isPending;
  useUnsavedChanges(Boolean(endOn || departureReason || note || record.isPending));

  return (
    <RecordPanel
      title={t(($) => $['employment.recordEnd'])}
      description={t(($) => $['employment.endHelp'])}
      busy={record.isPending}
      onClose={onClose}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (ready) void form.handleSubmit();
        }}
      >
        <TextField
          label={t(($) => $['employment.end'])}
          type="date"
          min={period.startOn}
          value={endOn}
          disabled={record.isPending}
          onChange={(value) => form.setFieldValue('endOn', value)}
        />
        <DepartureReasonField
          value={departureReason}
          onChange={(value) => form.setFieldValue('departureReason', value)}
          disabled={record.isPending}
        />
        <TextField
          label={t(($) => $['employment.departureNote'])}
          rows={3}
          maxLength={2000}
          value={note}
          disabled={record.isPending}
          onChange={(value) => form.setFieldValue('note', value)}
        />
        <ErrorMessage error={record.error} />
        <Button type="submit" className="w-fit" disabled={!ready}>
          {t(($) => $['employment.saveEnd'])}
        </Button>
      </form>
    </RecordPanel>
  );
}

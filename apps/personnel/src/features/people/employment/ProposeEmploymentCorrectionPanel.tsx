import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  employmentApi,
  existingEmploymentSources,
  type EmploymentPeriod,
  type ExistingEmploymentSource,
  type PersonEmploymentWorkspace,
  type ProposeEmploymentCorrection,
} from './api';

export function ProposeEmploymentCorrectionPanel({
  path,
  period,
  onClose,
  onSaved,
}: {
  path: Parameters<typeof employmentApi.proposeCorrection>[0];
  period: EmploymentPeriod & { existingSource: ExistingEmploymentSource };
  onClose: () => void;
  onSaved: (workspace: PersonEmploymentWorkspace) => Promise<void>;
}) {
  const { t } = useTranslation('personnel');
  const [correctionId] = useState(() => crypto.randomUUID());
  const save = useMutation({
    mutationFn: (body: ProposeEmploymentCorrection) =>
      employmentApi.proposeCorrection(path, period.id, body),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: {
      startOn: period.startOn,
      source: period.existingSource,
      evidenceReference: '',
      reason: '',
    },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({
          correctionId,
          expected: { startOn: period.startOn, source: period.existingSource },
          expectedEndOn: period.endOn ?? null,
          proposed: { startOn: value.startOn, source: value.source },
          evidenceReference: value.evidenceReference.trim(),
          reason: value.reason.trim(),
        });
      } catch {
        // Keep the proposal available for editing or retry.
      }
    },
  });
  const { startOn, source, evidenceReference, reason } = useSelector(
    form.store,
    (state) => state.values,
  );
  const hasChanged = startOn !== period.startOn || source !== period.existingSource;
  const ready = Boolean(startOn && hasChanged && evidenceReference.trim() && reason.trim());
  useUnsavedChanges(Boolean(hasChanged || evidenceReference || reason || save.isPending));

  return (
    <RecordPanel
      title={t(($) => $['employment.correction.propose'])}
      description={t(($) => $['employment.correction.proposeHelp'])}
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
        <TextField
          label={t(($) => $['employment.start'])}
          type="date"
          value={startOn}
          disabled={save.isPending || Boolean(period.endOn)}
          onChange={(value) => form.setFieldValue('startOn', value)}
        />
        <FieldSelect
          label={t(($) => $['employment.existingSource'])}
          options={existingEmploymentSources.map((value) => ({
            value,
            label: t(($) => $[`employment.source.${value}`]),
          }))}
          value={source}
          disabled={save.isPending}
          onChange={(selected) => {
            const value = existingEmploymentSources.find((item) => item === selected);
            if (value) form.setFieldValue('source', value);
          }}
        />
        <TextField
          label={t(($) => $['employment.correction.evidence'])}
          value={evidenceReference}
          maxLength={500}
          disabled={save.isPending}
          onChange={(value) => form.setFieldValue('evidenceReference', value)}
        />
        <TextField
          label={t(($) => $['employment.correction.reason'])}
          value={reason}
          rows={3}
          maxLength={1000}
          disabled={save.isPending}
          onChange={(value) => form.setFieldValue('reason', value)}
        />
        <ErrorMessage error={save.error} />
        <Button className="w-fit" type="submit" disabled={!ready || save.isPending}>
          {t(($) => $['employment.correction.submit'])}
        </Button>
      </form>
    </RecordPanel>
  );
}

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
import { employmentApi, type PersonEmploymentWorkspace } from './api';

type Source = NonNullable<Parameters<typeof employmentApi.recordExisting>[1]['source']>;
const sources: readonly Source[] = [
  'EmploymentAgreement',
  'PreviousHrSystem',
  'OtherPersonnelRecord',
];

export function RecordExistingEmploymentPanel({
  path,
  onClose,
  onSaved,
}: {
  path: Parameters<typeof employmentApi.recordExisting>[0];
  onClose: () => void;
  onSaved: (workspace: PersonEmploymentWorkspace) => Promise<void>;
}) {
  const { t } = useTranslation('personnel');
  const [recordId] = useState(() => crypto.randomUUID());
  const record = useMutation({
    mutationFn: (body: Parameters<typeof employmentApi.recordExisting>[1]) =>
      employmentApi.recordExisting(path, body),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { startOn: '', source: null as Source | null },
    onSubmit: async ({ value }) => {
      if (!value.source) return;
      try {
        await record.mutateAsync({ recordId, startOn: value.startOn, source: value.source });
      } catch {
        // Keep the verified details available for correction or retry.
      }
    },
  });
  const { startOn, source } = useSelector(form.store, (state) => state.values);
  const ready = Boolean(startOn && source && !record.isPending);
  useUnsavedChanges(Boolean(startOn || source || record.isPending));

  return (
    <RecordPanel
      title={t(($) => $['employment.recordExisting'])}
      description={t(($) => $['employment.existingHelp'])}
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
          label={t(($) => $['employment.start'])}
          type="date"
          value={startOn}
          disabled={record.isPending}
          onChange={(value) => form.setFieldValue('startOn', value)}
        />
        <FieldSelect
          label={t(($) => $['employment.existingSource'])}
          options={sources.map((value) => ({
            value,
            label: t(($) => $[`employment.source.${value}`]),
          }))}
          value={source ?? ''}
          onChange={(selected) =>
            form.setFieldValue('source', sources.find((value) => value === selected) ?? null)
          }
          disabled={record.isPending}
        />
        <ErrorMessage error={record.error} />
        <Button type="submit" className="w-fit" disabled={!ready}>
          {t(($) => $['employment.saveExisting'])}
        </Button>
      </form>
    </RecordPanel>
  );
}

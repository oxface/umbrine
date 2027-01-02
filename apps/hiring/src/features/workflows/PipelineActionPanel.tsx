import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { workflowsApi, type Pipeline, type PipelineAction } from './api';

const needsReason = [
  'Hold',
  'Decline',
  'Withdraw',
  'Clarify',
  'DeclineOffer',
  'KeepPriorDecision',
  'DeclineAfterCorrection',
];

export function PipelineActionPanel({
  organizationSlug,
  pipeline,
  action,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  pipeline: Pipeline;
  action: PipelineAction;
  onClose: () => void;
  onSaved: (pipeline: Pipeline) => void;
}) {
  const { t } = useTranslation('hiring');
  const record = useMutation({
    mutationFn: (value: {
      reason: string;
      startDate: string;
      externalReference: string;
      handoffNotes: string;
    }) =>
      workflowsApi.record(organizationSlug, pipeline.considerationSlug, {
        ...value,
        startDate: value.startDate || null,
        externalReference: value.externalReference || null,
        expectedVersion: pipeline.version,
        evidenceVersion: pipeline.evidenceVersion,
        action,
      }),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { reason: '', startDate: '', externalReference: '', handoffNotes: '' },
    onSubmit: ({ value }) => {
      record.mutate(value);
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty || record.isPending);
  const label = t(($) => $[`workflow.action.${action}`]);
  return (
    <RecordPanel title={label} onClose={onClose} busy={record.isPending}>
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        {action === 'ConfirmHire' && (
          <TextField
            type="date"
            label={t(($) => $['workflow.startDate'])}
            value={values.startDate}
            disabled={record.isPending}
            onChange={(date) => form.setFieldValue('startDate', date)}
          />
        )}
        {action === 'SendOffer' && (
          <form.Field name="externalReference">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $['workflow.externalReference'])}
                maxLength={500}
                disabled={record.isPending}
              />
            )}
          </form.Field>
        )}
        <form.Field name="reason">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['workflow.reason'])}
              maxLength={4000}
              disabled={record.isPending}
            />
          )}
        </form.Field>
        {action === 'Advance' && (
          <form.Field name="handoffNotes">
            {(field) => (
              <FormTextField
                field={field}
                rows={4}
                label={t(($) => $['workflow.handoffNotes'])}
                description={t(($) => $['workflow.handoffNotesHelp'])}
                maxLength={4000}
                disabled={record.isPending}
              />
            )}
          </form.Field>
        )}
        <ErrorMessage error={record.error} />
        <Button
          type="submit"
          disabled={
            record.isPending ||
            (action === 'ConfirmHire' && !values.startDate) ||
            (needsReason.includes(action) && !values.reason.trim())
          }
        >
          {label}
        </Button>
      </form>
    </RecordPanel>
  );
}

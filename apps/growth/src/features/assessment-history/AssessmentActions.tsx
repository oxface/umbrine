import { SaveIcon, PencilIcon } from 'lucide-react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { Assessment } from './api';
export function AssessmentActions({
  record,
  disabled,
  onAction,
}: {
  record: Assessment;
  disabled: boolean;
  onAction: (reason: string | null) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  return (
    <section className="space-y-4">
      {record.state === 'draft' ? (
        <Button disabled={disabled} onClick={() => onAction(null)}>
          <SaveIcon aria-hidden="true" />
          {t(($) => $.record)}
        </Button>
      ) : (
        <CorrectionForm disabled={disabled} onSubmit={onAction} />
      )}
    </section>
  );
}
function CorrectionForm({
  disabled,
  onSubmit,
}: {
  disabled: boolean;
  onSubmit: (reason: string) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  const form = useForm({
    defaultValues: { reason: '' },
    onSubmit: ({ value }) => {
      if (!disabled && value.reason.trim()) onSubmit(value.reason);
    },
  });
  const text = useSelector(form.store, (state) => state.values.reason);
  useUnsavedChanges(!!text);
  return (
    <form
      className="grid gap-4 rounded-xl border border-border p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <p className="text-sm">{t(($) => $.correctionHelp)}</p>
      <form.Field
        name="reason"
        validators={{
          onSubmit: ({ value }) => (!value.trim() ? t(($) => $.requiredText) : undefined),
        }}
      >
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $.correctionReason)}
            rows={3}
            maxLength={16000}
            disabled={disabled}
          />
        )}
      </form.Field>
      <Button
        className="justify-self-start"
        variant="outline"
        type="submit"
        disabled={disabled || !text.trim()}
      >
        <PencilIcon aria-hidden="true" />
        {t(($) => $.correction)}
      </Button>
    </form>
  );
}

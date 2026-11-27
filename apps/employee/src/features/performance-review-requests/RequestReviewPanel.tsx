import { useMutation } from '@tanstack/react-query';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { reviewRequestsApi } from './api';

export function RequestReviewPanel({
  organizationSlug,
  onClose,
  onSent,
}: {
  organizationSlug: string;
  onClose: () => void;
  onSent: () => Promise<void>;
}) {
  const { t } = useTranslation('performanceReviews');
  const send = useMutation({
    mutationFn: (note: string) => reviewRequestsApi.submit(organizationSlug, note),
    onSuccess: onSent,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { note: '' },
    onSubmit: ({ value }) => send.mutateAsync(value.note).catch(() => undefined),
  });
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty && !send.isSuccess);

  return (
    <RecordPanel
      title={t(($) => $.requestReview)}
      description={t(($) => $.requestPrivacy)}
      onClose={onClose}
      busy={send.isPending}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field name="note">
          {(field) => (
            <FormTextField
              field={field}
              rows={5}
              label={t(($) => $.optionalRequestNote)}
              maxLength={2000}
              disabled={send.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={send.error} />
        <Button className="justify-self-start" type="submit" disabled={send.isPending}>
          {t(($) => $.sendRequest)}
        </Button>
      </form>
    </RecordPanel>
  );
}

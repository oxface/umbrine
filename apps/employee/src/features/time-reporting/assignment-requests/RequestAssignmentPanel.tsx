import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { myAssignmentRequestsApi, type RequestAssignment } from './api';
import { useMyAssignmentRequestMutation } from './useMyAssignmentRequests';

export function RequestAssignmentPanel({
  organizationSlug,
  initialDate,
  onClose,
  onRequested,
}: {
  organizationSlug: string;
  initialDate: string;
  onClose: () => void;
  onRequested: () => void;
}) {
  const { t } = useTranslation('projects');
  const request = useMyAssignmentRequestMutation(organizationSlug, (body: RequestAssignment) =>
    myAssignmentRequestsApi.request(organizationSlug, body),
  );
  const form = useForm({
    defaultValues: { workDate: initialDate, description: '' },
    onSubmit: async ({ value }) => {
      if (request.isPending) return;
      try {
        await request.mutateAsync({
          workDate: value.workDate,
          description: value.description.trim(),
        });
        form.reset();
        onRequested();
      } catch {
        // Retain the description and date if submission fails.
      }
    },
  });
  const ready = useSelector(
    form.store,
    ({ values }) => !!values.workDate && !!values.description.trim(),
  );
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || request.isPending);

  return (
    <RecordPanel
      title={t(($) => $.newAssignmentRequest)}
      onClose={onClose}
      busy={request.isPending}
    >
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (ready) void form.handleSubmit();
        }}
      >
        <form.Field name="workDate">
          {(field) => (
            <FormTextField
              field={field}
              type="date"
              label={t(($) => $.requestWorkDate)}
              disabled={request.isPending}
            />
          )}
        </form.Field>
        <form.Field name="description">
          {(field) => (
            <FormTextField
              field={field}
              rows={4}
              label={t(($) => $.requestWorkDescription)}
              description={t(($) => $.assignmentRequestHelp)}
              maxLength={500}
              disabled={request.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={request.error} />
        <Button type="submit" disabled={!ready || request.isPending}>
          {t(($) => $.sendAssignmentRequest)}
        </Button>
      </form>
    </RecordPanel>
  );
}

import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { ProjectAssignment } from './api';
import { useEndAssignment } from './useProjectAssignments';

export function EndAssignment({
  organizationSlug,
  projectId,
  assignment,
  person,
  onClose,
  onEnded,
}: {
  organizationSlug: string;
  projectId: string;
  assignment: ProjectAssignment;
  person: string;
  onClose: () => void;
  onEnded: () => void;
}) {
  const { t } = useTranslation('projects');
  const end = useEndAssignment(organizationSlug, projectId, assignment.id);
  const form = useForm({
    defaultValues: { endsOn: '' },
    onSubmit: async ({ value }) => {
      try {
        await end.mutateAsync(value.endsOn);
        form.reset();
        onEnded();
      } catch {
        // The mutation reports the failure and preserves the selected date.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || end.isPending);

  return (
    <RecordPanel
      title={t(($) => $.endAssignment)}
      description={t(($) => $.endAssignmentHelp)}
      onClose={onClose}
      busy={end.isPending}
    >
      <div className="space-y-0.5">
        <p className="m-0 font-medium wrap-break-word">{person}</p>
        <p className="m-0 text-sm wrap-break-word text-muted-foreground">
          {assignment.responsibility}
        </p>
      </div>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field
          name="endsOn"
          validators={{
            onSubmit: ({ value }) => {
              if (!value) return t(($) => $.requiredEndDate);
              if (value < assignment.startsOn) return t(($) => $.invalidEndDate);
            },
          }}
        >
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.endDate)}
              type="date"
              min={assignment.startsOn}
              max="9999-12-31"
              disabled={end.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={end.error} />
        <Button type="submit" disabled={end.isPending}>
          {t(($) => $.endAssignment)}
        </Button>
      </form>
    </RecordPanel>
  );
}

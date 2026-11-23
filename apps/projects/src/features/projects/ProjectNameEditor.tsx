import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRenameProject } from './useProjectCatalogue';

export function ProjectNameEditor({
  organizationSlug,
  projectId,
  expectedName,
  onClose,
}: {
  organizationSlug: string;
  projectId: string;
  expectedName: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('projects');
  const rename = useRenameProject(organizationSlug, projectId);
  const form = useForm({
    defaultValues: { name: expectedName },
    onSubmit: async ({ value }) => {
      try {
        await rename.mutateAsync({ name: value.name.trim(), expectedName });
        form.reset();
        onClose();
      } catch {
        // Keep the proposed name visible with the mutation error.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || rename.isPending);

  return (
    <RecordPanel title={t(($) => $.renameProject)} onClose={onClose} busy={rename.isPending}>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field
          name="name"
          validators={{
            onSubmit: ({ value }) => (value.trim() ? undefined : t(($) => $.requiredName)),
          }}
        >
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.projectName)}
              maxLength={200}
              disabled={rename.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={rename.error} />
        <Button type="submit" disabled={!dirty || rename.isPending}>
          {t(($) => $.saveProjectName)}
        </Button>
      </form>
    </RecordPanel>
  );
}

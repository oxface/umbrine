import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { ProjectArticle } from './api';
import { useSaveProjectArticle } from './useProjectCatalogue';

export function ProjectArticleEditor({
  organizationSlug,
  projectId,
  article,
  onClose,
}: {
  organizationSlug: string;
  projectId: string;
  article?: ProjectArticle;
  onClose: () => void;
}) {
  const { t } = useTranslation('projects');
  const save = useSaveProjectArticle(organizationSlug, projectId, article);
  const form = useForm({
    defaultValues: { name: article?.name ?? '' },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value.name.trim());
        form.reset();
        onClose();
      } catch {
        // Preserve the proposed article name for correction.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);

  return (
    <RecordPanel
      title={article ? t(($) => $.renameArticle) : t(($) => $.addArticle)}
      onClose={onClose}
      busy={save.isPending}
    >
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
              label={t(($) => $.articleName)}
              maxLength={200}
              disabled={save.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={save.error} />
        <Button type="submit" disabled={!dirty || save.isPending}>
          {t(($) => $.saveArticle)}
        </Button>
      </form>
    </RecordPanel>
  );
}

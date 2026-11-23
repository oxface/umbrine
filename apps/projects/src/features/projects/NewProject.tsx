import { useForm, useSelector } from '@tanstack/react-form';
import { useNavigate } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { ProjectCatalogue } from './api';
import { useCreateProject } from './useProjectCatalogue';

export function NewProject({
  organizationSlug,
  accounts,
  onClose,
}: {
  organizationSlug: string;
  accounts: ProjectCatalogue['customerAccounts'];
  onClose: () => void;
}) {
  const { t } = useTranslation('projects');
  const navigate = useNavigate();
  const create = useCreateProject(organizationSlug);
  const form = useForm({
    defaultValues: {
      name: '',
      customerAccountId: '',
    },
    onSubmit: async ({ value }) => {
      try {
        const project = await create.mutateAsync({
          name: value.name.trim(),
          customerAccountId: value.customerAccountId || null,
        });
        form.reset();
        onClose();
        await navigate({
          to: '/organizations/$organizationSlug/projects/$projectId',
          params: { organizationSlug, projectId: project.id },
          ignoreBlocker: true,
        });
      } catch {
        // The mutation reports creation errors and preserves the entered values.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || create.isPending);
  const accountOptions = [
    { label: t(($) => $.internalProject), value: '' },
    ...accounts.map((account) => ({ label: account.name, value: account.id })),
  ];

  return (
    <RecordPanel title={t(($) => $.newProject)} onClose={onClose} busy={create.isPending}>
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
              disabled={create.isPending}
            />
          )}
        </form.Field>
        <form.Field name="customerAccountId">
          {(field) => (
            <FieldSelect
              label={t(($) => $.customerAccount)}
              value={field.state.value}
              onChange={field.handleChange}
              options={accountOptions}
              disabled={create.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={create.error} />
        <Button type="submit" disabled={create.isPending}>
          {t(($) => $.createProject)}
        </Button>
      </form>
    </RecordPanel>
  );
}

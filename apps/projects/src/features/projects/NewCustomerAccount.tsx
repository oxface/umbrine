import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useCreateCustomerAccount } from './useProjectCatalogue';

export function NewCustomerAccount({
  organizationSlug,
  onClose,
  onCreated,
}: {
  organizationSlug: string;
  onClose: () => void;
  onCreated: () => void;
}) {
  const { t } = useTranslation('projects');
  const create = useCreateCustomerAccount(organizationSlug);
  const form = useForm({
    defaultValues: { name: '' },
    onSubmit: async ({ value }) => {
      try {
        await create.mutateAsync(value.name.trim());
        form.reset();
        onCreated();
      } catch {
        // The mutation reports the failure and preserves the entered name.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || create.isPending);

  return (
    <RecordPanel title={t(($) => $.newCustomerAccount)} onClose={onClose} busy={create.isPending}>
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
              label={t(($) => $.customerAccountName)}
              maxLength={200}
              disabled={create.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={create.error} />
        <Button type="submit" disabled={create.isPending}>
          {t(($) => $.createCustomerAccount)}
        </Button>
      </form>
    </RecordPanel>
  );
}

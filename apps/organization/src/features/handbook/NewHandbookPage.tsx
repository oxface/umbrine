import { useForm, useSelector } from '@tanstack/react-form';
import { useNavigate } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useCreateHandbookPage } from './useHandbookAuthoring';

export function NewHandbookPage({
  organizationSlug,
  onClose,
}: {
  organizationSlug: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('handbook');
  const navigate = useNavigate();
  const create = useCreateHandbookPage(organizationSlug);
  const form = useForm({
    defaultValues: { title: '', slug: '' },
    onSubmit: async ({ value }) => {
      try {
        const page = await create.mutateAsync({
          slug: value.slug.trim(),
          title: value.title.trim(),
          section: '',
          position: 0,
          markdown: '',
        });
        form.reset();
        onClose();
        await navigate({
          to: '/organizations/$organizationSlug/handbook/pages/$pageSlug',
          params: { organizationSlug, pageSlug: page.slug },
          ignoreBlocker: true,
        });
      } catch {
        // The mutation reports creation errors and preserves the entered values.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || create.isPending);

  return (
    <RecordPanel title={t(($) => $.newPage)} onClose={onClose} busy={create.isPending}>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field name="title">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.title)}
              maxLength={200}
              disabled={create.isPending}
            />
          )}
        </form.Field>
        <form.Field
          name="slug"
          validators={{
            onSubmit: ({ value }) => {
              if (value.trim() === 'calendar') return t(($) => $.reservedPageAddress);
              if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(value.trim()))
                return t(($) => $.invalidPageAddress);
            },
          }}
        >
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.pageAddress)}
              description={t(($) => $.pageAddressHelp)}
              maxLength={63}
              disabled={create.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={create.error} />
        <Button type="submit" disabled={create.isPending}>
          {t(($) => $.createDraft)}
        </Button>
      </form>
    </RecordPanel>
  );
}

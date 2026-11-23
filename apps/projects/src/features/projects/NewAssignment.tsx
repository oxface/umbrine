import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useCreateAssignment } from './useProjectAssignments';

export function NewAssignment({
  organizationSlug,
  projectId,
  people,
  onClose,
  onCreated,
}: {
  organizationSlug: string;
  projectId: string;
  people: { value: string; label: string }[];
  onClose: () => void;
  onCreated: () => void;
}) {
  const { t } = useTranslation('projects');
  const create = useCreateAssignment(organizationSlug, projectId);
  const form = useForm({
    defaultValues: { personId: '', responsibility: '', startsOn: '', endsOn: '' },
    onSubmit: async ({ value }) => {
      if (!value.personId || create.isPending) return;

      try {
        await create.mutateAsync({
          personId: value.personId,
          responsibility: value.responsibility.trim(),
          startsOn: value.startsOn,
          endsOn: value.endsOn || null,
        });
        form.reset();
        onCreated();
      } catch {
        // The mutation reports the failure and preserves the assignment details.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const personId = useSelector(form.store, (state) => state.values.personId);
  const startsOn = useSelector(form.store, (state) => state.values.startsOn);
  useUnsavedChanges(dirty || create.isPending);

  return (
    <RecordPanel title={t(($) => $.newAssignment)} onClose={onClose} busy={create.isPending}>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field name="personId">
          {(field) => (
            <FieldSelect
              label={t(($) => $.person)}
              value={field.state.value}
              onChange={field.handleChange}
              options={people}
              disabled={create.isPending}
            />
          )}
        </form.Field>
        <form.Field
          name="responsibility"
          validators={{
            onSubmit: ({ value }) =>
              value.trim() ? undefined : t(($) => $.requiredResponsibility),
          }}
        >
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.responsibility)}
              description={t(($) => $.responsibilityHelp)}
              maxLength={200}
              disabled={create.isPending}
            />
          )}
        </form.Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <form.Field
            name="startsOn"
            validators={{
              onSubmit: ({ value }) => (value ? undefined : t(($) => $.requiredStartDate)),
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.startDate)}
                type="date"
                min="0001-01-01"
                max="9999-12-31"
                disabled={create.isPending}
              />
            )}
          </form.Field>
          <form.Field
            name="endsOn"
            validators={{
              onSubmit: ({ value, fieldApi }) =>
                value && value < fieldApi.form.state.values.startsOn
                  ? t(($) => $.invalidEndDate)
                  : undefined,
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.endDate)}
                description={t(($) => $.optionalEndDate)}
                type="date"
                min={startsOn || '0001-01-01'}
                max="9999-12-31"
                disabled={create.isPending}
              />
            )}
          </form.Field>
        </div>
        <ErrorMessage error={create.error} />
        <Button type="submit" disabled={!personId || create.isPending}>
          {t(($) => $.addAssignment)}
        </Button>
      </form>
    </RecordPanel>
  );
}

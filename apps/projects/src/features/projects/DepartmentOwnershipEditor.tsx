import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { DepartmentOwnership, OwnershipKind } from './ownership-api';
import { useTransferDepartmentOwnership } from './useDepartmentOwnership';

export function DepartmentOwnershipEditor({
  organizationSlug,
  kind,
  id,
  initial,
  eligibleDepartments,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  kind: OwnershipKind;
  id: string;
  initial: DepartmentOwnership;
  eligibleDepartments: DepartmentOwnership['eligibleDepartments'];
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation('projects');
  const save = useTransferDepartmentOwnership(organizationSlug, kind, id);
  const organizationOwner = t(($) => $.organizationOwner);
  const form = useForm({
    defaultValues: { departmentId: initial.department?.id ?? '' },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({
          departmentId: value.departmentId || null,
          expectedVersion: initial.version,
        });
        form.reset();
        onSaved();
      } catch {
        // Preserve the selected owner with the mutation error.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);

  return (
    <RecordPanel
      title={t(($) => $.changeOwner)}
      description={t(
        ($) => $[kind === 'customer-account' ? 'accountOwnershipHelp' : 'projectOwnershipHelp'],
      )}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (dirty && !save.isPending) void form.handleSubmit();
        }}
      >
        <form.Field name="departmentId">
          {(field) => (
            <FieldSelect
              label={t(($) => $.owningDepartment)}
              value={field.state.value}
              onChange={field.handleChange}
              options={[
                { value: '', label: organizationOwner },
                ...eligibleDepartments.map(({ id, name }) => ({ value: id, label: name })),
              ]}
              disabled={save.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={save.error} />
        <Button type="submit" disabled={!dirty || save.isPending}>
          {t(($) => $.saveOwnership)}
        </Button>
      </form>
    </RecordPanel>
  );
}

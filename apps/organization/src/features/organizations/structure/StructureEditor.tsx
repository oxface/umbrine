import { useState, type ReactNode } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@umbrine/ui/components/alert-dialog';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  kindLabels,
  type StructureDefinition,
  type StructureDefinitionKind,
  type StructureVersion,
} from './api';
import { OwnershipRetirementReferences } from './OwnershipRetirementReferences';
import type { useOrganizationStructure } from './useOrganizationStructure';

export function StructureEditor({
  initialVersion,
  definition,
  definitions,
  parentLabels,
  kind,
  save,
  archive,
  canManage,
  initialTab,
  leadDetails,
  unitPeople,
  onClose,
  onSaved,
}: {
  initialVersion: StructureVersion;
  definition?: StructureDefinition;
  definitions: StructureDefinition[];
  parentLabels: ReadonlyMap<string, string>;
  kind: StructureDefinitionKind;
  save: ReturnType<typeof useOrganizationStructure>['save'];
  archive: ReturnType<typeof useOrganizationStructure>['archive'];
  canManage: boolean;
  initialTab: 'general' | 'leads';
  leadDetails?: ReactNode;
  unitPeople?: ReactNode;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation('organization');
  const [confirm, setConfirm] = useState(false);
  const [section, setSection] = useState<string>(initialTab);
  const archived = Boolean(definition?.archivedAt);
  const editable = canManage && !archived;
  const busy = save.isPending || archive.isPending;
  const form = useForm({
    defaultValues: { kind, name: definition?.name ?? '', parentId: definition?.parentId ?? '' },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({
          id: definition?.id,
          kind: value.kind,
          name: value.name.trim(),
          parentId: value.parentId || null,
          expectedVersion: initialVersion,
        });
        form.reset();
        onSaved();
      } catch {
        // Preserve the editor values for correction or review.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || busy);
  const parentOptions = definitions
    .filter(
      (item) =>
        item.kind !== 'Location' &&
        item.id !== definition?.id &&
        (!item.archivedAt || (archived && item.id === definition?.parentId)),
    )
    .map((item) => ({ value: item.id, label: parentLabels.get(item.id) ?? item.name }));

  const general = (
    <form
      className="grid gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (editable && !busy && dirty) void form.handleSubmit();
      }}
    >
      {!definition && kind !== 'Location' && (
        <form.Field name="kind">
          {(field) => (
            <FieldSelect
              label={t(($) => $['structure.kind'])}
              labelSize="sm"
              options={[
                { value: 'Department', label: t(($) => $[kindLabels.Department]) },
                { value: 'BusinessUnit', label: t(($) => $[kindLabels.BusinessUnit]) },
              ]}
              value={field.state.value}
              onChange={(value) => {
                if (value === 'Department' || value === 'BusinessUnit') field.handleChange(value);
              }}
              disabled={busy}
            />
          )}
        </form.Field>
      )}
      <form.Field
        name="name"
        validators={{
          onSubmit: ({ value }) =>
            value.trim() ? undefined : t(($) => $['structure.nameRequired']),
        }}
      >
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['structure.name'])}
            maxLength={120}
            disabled={busy || !editable}
          />
        )}
      </form.Field>
      {kind !== 'Location' && (
        <form.Field name="parentId">
          {(field) => (
            <FieldSelect
              label={t(($) => $['structure.parent'])}
              labelSize="sm"
              value={field.state.value}
              options={[{ value: '', label: t(($) => $['structure.noParent']) }, ...parentOptions]}
              onChange={field.handleChange}
              disabled={busy || !editable}
            />
          )}
        </form.Field>
      )}
      <ErrorMessage error={save.error} />
      {editable && (
        <div className="flex flex-wrap gap-2">
          <Button type="submit" disabled={busy || !dirty}>
            {t(($) => $['structure.save'])}
          </Button>
          {definition && (
            <AlertDialog
              open={confirm}
              onOpenChange={(open) => {
                if (archive.isPending) return;
                archive.reset();
                setConfirm(open);
              }}
            >
              <AlertDialogTrigger
                render={<Button type="button" variant="outline" />}
                disabled={busy}
              >
                {t(($) => $['structure.archive'])}
              </AlertDialogTrigger>
              <AlertDialogContent>
                <AlertDialogHeader>
                  <AlertDialogTitle>
                    {t(($) => $['structure.archiveTitle'], { name: definition.name })}
                  </AlertDialogTitle>
                  <AlertDialogDescription>
                    {t(($) => $['structure.archiveDescription'])}
                  </AlertDialogDescription>
                </AlertDialogHeader>
                <ErrorMessage error={archive.error} />
                <OwnershipRetirementReferences error={archive.error} />
                <AlertDialogFooter>
                  <AlertDialogCancel disabled={busy}>
                    {t(($) => $['structure.cancel'])}
                  </AlertDialogCancel>
                  <AlertDialogAction
                    type="button"
                    disabled={busy}
                    onClick={() => {
                      archive.mutate(
                        { id: definition.id, version: initialVersion },
                        {
                          onSuccess: () => {
                            form.reset();
                            onSaved();
                          },
                        },
                      );
                    }}
                  >
                    {t(($) => $['structure.archive'])}
                  </AlertDialogAction>
                </AlertDialogFooter>
              </AlertDialogContent>
            </AlertDialog>
          )}
        </div>
      )}
    </form>
  );

  return (
    <RecordPanel
      title={
        definition?.name ??
        t(($) => $[kind === 'Location' ? 'structure.addLocation' : 'structure.addUnit'])
      }
      busy={busy}
      onClose={onClose}
    >
      {leadDetails ? (
        <RecordTabs
          label={definition?.name ?? t(($) => $['structure.title'])}
          value={section}
          onValueChange={setSection}
          keepMounted
          items={[
            { value: 'general', label: t(($) => $['organizationView.general']), content: general },
            { value: 'leads', label: t(($) => $['structure.unitLeads']), content: leadDetails },
            ...(unitPeople
              ? [
                  {
                    value: 'people',
                    label: t(($) => $['structure.unitPeople']),
                    content: section === 'people' ? unitPeople : null,
                  },
                ]
              : []),
          ]}
        />
      ) : (
        general
      )}
    </RecordPanel>
  );
}

import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { reviewScheduleApi, type ScheduleEntry } from './api';

export function CadenceAssignmentField({
  organizationSlug,
  entry,
  onChanged,
  onBusy,
}: {
  organizationSlug: string;
  entry: ScheduleEntry;
  onChanged: (entry: ScheduleEntry) => Promise<void>;
  onBusy: (busy: boolean) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const current = entry.selectedCadenceAssignmentId ?? '';
  const [selection, setSelection] = useState<{
    id: string;
    version: ScheduleEntry['cadenceChoiceVersion'];
  }>();
  const value = selection?.id ?? current;
  const dirty = !!selection && value !== current;
  const save = useMutation({
    mutationFn: ({ id, version }: NonNullable<typeof selection>) =>
      reviewScheduleApi.chooseCadence(organizationSlug, entry.person.personSlug, {
        assignmentId: id || null,
        expectedVersion: version,
      }),
    onMutate: () => onBusy(true),
    onSuccess: async (result) => {
      await onChanged(result);
      setSelection(undefined);
    },
    onSettled: () => onBusy(false),
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(dirty && !save.isSuccess);

  return (
    <div className="grid gap-3 border-t border-border pt-4">
      <FieldSelect
        label={t(($) => $.cadenceAssignment)}
        value={value}
        options={[
          { value: '', label: t(($) => $.chooseCadenceAssignment) },
          ...entry.cadenceAssignments.map(({ id, profileName, careerLevel }) => ({
            value: id,
            label: `${profileName} · ${careerLevel}`,
          })),
        ]}
        onChange={(id) =>
          setSelection({ id, version: selection?.version ?? entry.cadenceChoiceVersion })
        }
        disabled={save.isPending}
      />
      <ErrorMessage error={save.error} />
      <div className="flex flex-wrap items-center gap-3">
        <Button
          variant="outline"
          disabled={!dirty || save.isPending}
          onClick={() => selection && save.mutate(selection)}
        >
          {t(($) => $.saveCadenceAssignment)}
        </Button>
        {save.isSuccess && !dirty && (
          <SaveStatus state="saved" label={t(($) => $.cadenceAssignmentSaved)} />
        )}
      </div>
    </div>
  );
}

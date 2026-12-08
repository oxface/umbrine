import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  checklistApi,
  type ChecklistAddress,
  type ChecklistCase,
  type ChecklistWorkspace,
} from './api';

type Assignment = {
  activityId: string;
  assigneeId: string;
};

export function ChecklistReassignment({
  address,
  item,
  members,
  busy,
  onSaved,
  onConflict,
}: {
  address: ChecklistAddress;
  item: ChecklistCase;
  members: ChecklistWorkspace['members'];
  busy: boolean;
  onSaved: (workspace: ChecklistWorkspace) => Promise<void>;
  onConflict: () => Promise<void>;
}) {
  const { t } = useTranslation('personnel');
  const [edit, setEdit] = useState<Assignment>();
  const mutation = useMutation({
    mutationFn: checklistApi(address).reassignActivity,
    onSuccess: async (workspace) => {
      setEdit(undefined);
      await onSaved(workspace);
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return onConflict();
    },
    meta: { errorDisplay: 'inline' },
  });
  const available = item.activities.filter(
    (activity) =>
      !activity.completedAt && members.some((member) => member.userId !== activity.assigneeId),
  );
  const activity = available.find((row) => row.id === edit?.activityId);
  const replacements = activity
    ? members.filter((member) => member.userId !== activity.assigneeId)
    : [];
  const ready = replacements.some((member) => member.userId === edit?.assigneeId);
  const disabled = busy || mutation.isPending;
  useUnsavedChanges(Boolean(edit?.assigneeId) || mutation.isPending);

  if (!edit && !available.length) return null;

  return (
    <>
      <Button
        size="sm"
        variant="outline"
        className="w-fit"
        disabled={disabled}
        onClick={() => {
          mutation.reset();
          setEdit({ activityId: '', assigneeId: '' });
        }}
      >
        {t(($) => $['checklistAssignment.reassign'])}
      </Button>
      {edit && (
        <RecordPanel
          title={t(($) => $['checklistAssignment.reassign'])}
          busy={disabled}
          onClose={() => setEdit(undefined)}
        >
          <form
            className="grid gap-4"
            onSubmit={(event) => {
              event.preventDefault();
              // Submit against the case as currently displayed, so a retry after a conflicting
              // refetch is checked against the refreshed version, not the one seen on opening.
              if (ready && !disabled) mutation.mutate({ ...edit, expectedVersion: item.version });
            }}
          >
            <FieldSelect
              label={t(($) => $['onboarding.activity'])}
              value={edit.activityId}
              disabled={disabled}
              options={available.map((row) => ({ value: row.id, label: row.title }))}
              onChange={(activityId) => setEdit({ ...edit, activityId, assigneeId: '' })}
            />
            <FieldSelect
              label={t(($) => $['onboarding.assignee'])}
              value={edit.assigneeId}
              disabled={disabled || !activity}
              options={replacements.map((member) => ({ value: member.userId, label: member.name }))}
              onChange={(assigneeId) => setEdit({ ...edit, assigneeId })}
            />
            <ErrorMessage error={mutation.error} />
            <Button type="submit" className="w-fit" disabled={disabled || !ready}>
              {t(($) => $['checklistAssignment.save'])}
            </Button>
          </form>
        </RecordPanel>
      )}
    </>
  );
}

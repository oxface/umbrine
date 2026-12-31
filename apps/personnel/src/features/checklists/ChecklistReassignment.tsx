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
import { ChecklistChangeReview } from './ChecklistChangeReview';

// A selection stays bound to the case version and activity owner the coordinator reviewed when
// choosing the activity, so a newer assignment is never replaced without a fresh confirmation.
type Assignment = {
  reviewedVersion: ChecklistCase['version'];
  reviewedAssigneeId: string | null;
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
  const names = new Map(members.map((member) => [member.userId, member.name]));
  const owner = (userId: string | null) =>
    userId
      ? (names.get(userId) ?? t(($) => $['onboarding.inactiveAssignee']))
      : t(($) => $['onboarding.unassigned']);

  const available = item.activities.filter(
    (activity) =>
      !activity.completedAt && members.some((member) => member.userId !== activity.assigneeId),
  );
  const activity = available.find((row) => row.id === edit?.activityId);
  const replacements = activity
    ? members.filter((member) => member.userId !== activity.assigneeId)
    : [];
  const ready = replacements.some((member) => member.userId === edit?.assigneeId);
  const live = item.activities.find((row) => row.id === edit?.activityId);
  const stale = Boolean(edit?.activityId && String(edit.reviewedVersion) !== String(item.version));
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
          setEdit({
            reviewedVersion: item.version,
            reviewedAssigneeId: null,
            activityId: '',
            assigneeId: '',
          });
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
              if (ready && !stale && !disabled)
                mutation.mutate({
                  activityId: edit.activityId,
                  assigneeId: edit.assigneeId,
                  expectedVersion: edit.reviewedVersion,
                });
            }}
          >
            <FieldSelect
              label={t(($) => $['onboarding.activity'])}
              value={edit.activityId}
              disabled={disabled}
              options={available.map((row) => ({ value: row.id, label: row.title }))}
              onChange={(activityId) =>
                setEdit({
                  reviewedVersion: item.version,
                  reviewedAssigneeId:
                    available.find((row) => row.id === activityId)?.assigneeId ?? null,
                  activityId,
                  assigneeId: '',
                })
              }
            />
            <FieldSelect
              label={t(($) => $['onboarding.assignee'])}
              value={edit.assigneeId}
              disabled={disabled || !activity}
              options={replacements.map((member) => ({ value: member.userId, label: member.name }))}
              onChange={(assigneeId) => setEdit({ ...edit, assigneeId })}
            />
            {stale && (
              <ChecklistChangeReview
                disabled={disabled}
                rows={[
                  {
                    label: t(($) => $['checklistAssignment.reviewedAssignee']),
                    value: owner(edit.reviewedAssigneeId),
                  },
                  {
                    label: t(($) => $['checklistAssignment.currentAssignee']),
                    value: !live
                      ? t(($) => $['checklistAssignment.activityUnavailable'])
                      : live.completedAt
                        ? t(($) => $['onboarding.completed'])
                        : owner(live.assigneeId),
                  },
                  ...(edit.assigneeId
                    ? [
                        {
                          label: t(($) => $['checklistAssignment.proposedAssignee']),
                          value: owner(edit.assigneeId),
                        },
                      ]
                    : []),
                ]}
                onConfirm={() => {
                  // Rebase onto the case just reviewed; a choice it no longer admits is cleared.
                  mutation.reset();
                  setEdit({
                    reviewedVersion: item.version,
                    reviewedAssigneeId: live?.assigneeId ?? null,
                    activityId: activity ? edit.activityId : '',
                    assigneeId: ready ? edit.assigneeId : '',
                  });
                }}
              />
            )}
            {!stale && <ErrorMessage error={mutation.error} />}
            <Button type="submit" className="w-fit" disabled={disabled || stale || !ready}>
              {t(($) => $['checklistAssignment.save'])}
            </Button>
          </form>
        </RecordPanel>
      )}
    </>
  );
}

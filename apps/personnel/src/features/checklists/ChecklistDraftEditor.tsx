import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  checklistApi,
  type ChecklistAddress,
  type ChecklistActivityInput,
  type ChecklistCase,
  type ChecklistWorkspace,
} from './api';

import { ChecklistDraftAssistant } from './ChecklistDraftAssistant';

type Row = ChecklistActivityInput & { key: string };

export function ChecklistDraftEditor({
  address,
  item,
  members,
  onSaved,
  onClose,
}: {
  address: ChecklistAddress;
  item: ChecklistCase;
  members: ChecklistWorkspace['members'];
  onSaved: (next: ChecklistWorkspace) => void;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const client = useQueryClient();
  const [initial] = useState(item);
  const [assistantOpen, setAssistantOpen] = useState(false);
  const save = useMutation({
    mutationFn: (activities: Row[]) =>
      checklistApi(address).revise({
        expectedVersion: initial.version,
        activities: activities.map(({ id, title, kind, dueOn, assigneeId }) => ({
          id,
          title,
          kind,
          dueOn,
          assigneeId,
        })),
      }),
    onSuccess: onSaved,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409)
        return client.invalidateQueries({
          queryKey: [
            'person-checklist',
            user.id,
            address.organizationSlug,
            address.personSlug,
            address.process,
            address.periodId,
          ],
        });
    },
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: {
      activities: initial.activities.map(({ id, title, kind, dueOn, assigneeId }): Row => ({
        key: id,
        id,
        title,
        kind,
        dueOn,
        assigneeId,
      })),
    },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value.activities);
      } catch {
        // Keep the checklist available for correction.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const activities = useSelector(form.store, (state) => state.values.activities);
  const valid = activities.length > 0 && activities.every((row) => row.title.trim() && row.dueOn);
  useUnsavedChanges(dirty || save.isPending);

  function change(key: string, update: Partial<ChecklistActivityInput>) {
    form.setFieldValue('activities', (rows) =>
      rows.map((row) => (row.key === key ? { ...row, ...update } : row)),
    );
  }

  return (
    <RecordPanel
      title={t(($) => $['onboarding.editDraft'])}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (valid && dirty && !save.isPending) void form.handleSubmit();
        }}
      >
        <Button
          type="button"
          variant="outline"
          className="w-fit"
          aria-expanded={assistantOpen}
          onClick={() => setAssistantOpen((open) => !open)}
        >
          {t(($) => $['checklistAssistant.title'])}
        </Button>
        <div hidden={!assistantOpen}>
          <ChecklistDraftAssistant
            address={address}
            item={initial}
            open={assistantOpen}
            titles={activities.map((row) => row.title)}
            onApply={(titles) => {
              form.setFieldValue('activities', (rows) => [
                ...rows,
                ...titles.map((title): Row => ({
                  key: crypto.randomUUID(),
                  id: null,
                  title,
                  kind: 'External',
                  dueOn: initial.anchorOn,
                  assigneeId: null,
                })),
              ]);
            }}
          />
        </div>
        <fieldset disabled={save.isPending} className="grid gap-4">
          {activities.map((row) => (
            <div key={row.key} className="grid gap-3 rounded-lg border border-border p-4">
              <TextField
                label={t(($) => $['onboarding.activity'])}
                value={row.title}
                maxLength={160}
                onChange={(title) => change(row.key, { title })}
              />
              {address.process === 'onboarding' && (
                <FieldSelect
                  label={t(($) => $['onboarding.completion'])}
                  value={row.kind}
                  options={[
                    { value: 'External', label: t(($) => $['onboarding.kind.External']) },
                    { value: 'DirectManager', label: t(($) => $['onboarding.kind.DirectManager']) },
                  ]}
                  onChange={(kind) => {
                    if (kind === 'External' || kind === 'DirectManager') change(row.key, { kind });
                  }}
                />
              )}
              <div className="grid items-end gap-3 sm:grid-cols-2">
                <FieldSelect
                  label={t(($) => $['onboarding.assignee'])}
                  value={row.assigneeId ?? ''}
                  options={[
                    { value: '', label: t(($) => $['onboarding.unassigned']) },
                    ...members.map((member) => ({ value: member.userId, label: member.name })),
                  ]}
                  onChange={(id) => change(row.key, { assigneeId: id || null })}
                />
                <TextField
                  label={t(($) => $['onboarding.dueOn'])}
                  type="date"
                  value={row.dueOn}
                  onChange={(dueOn) => change(row.key, { dueOn })}
                />
              </div>
              <Button
                type="button"
                variant="ghost"
                size="sm"
                className="w-fit"
                onClick={() =>
                  form.setFieldValue('activities', (rows) =>
                    rows.filter((item) => item.key !== row.key),
                  )
                }
              >
                {t(($) => $['onboarding.removeActivity'])}
              </Button>
            </div>
          ))}
          <Button
            type="button"
            variant="outline"
            className="w-fit"
            disabled={activities.length >= 30}
            onClick={() =>
              form.setFieldValue('activities', (rows) => [
                ...rows,
                {
                  key: crypto.randomUUID(),
                  id: null,
                  title: '',
                  kind: 'External',
                  dueOn: initial.anchorOn,
                  assigneeId: null,
                },
              ])
            }
          >
            {t(($) => $['onboarding.addActivity'])}
          </Button>
        </fieldset>
        <ErrorMessage error={save.error} />
        <Button type="submit" className="w-fit" disabled={!valid || !dirty || save.isPending}>
          {t(($) => $['onboarding.saveDraft'])}
        </Button>
      </form>
    </RecordPanel>
  );
}

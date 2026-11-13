import { useEffect } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { roadmapApi, type Objective, type ObjectiveContent } from './api';
export type ObjectiveAction =
  | { kind: 'start' | 'reopen' }
  | { kind: 'complete'; description: string }
  | { kind: 'cancel'; reason: string };
export function useObjectiveEditor(
  organizationSlug: string,
  userId: string,
  initial: Objective,
  readOnly = false,
) {
  const client = useQueryClient();
  const action = useMutation({
    mutationFn: (request: ObjectiveAction): Promise<Objective> => {
      switch (request.kind) {
        case 'start':
          return roadmapApi.start(organizationSlug, editor.record);
        case 'reopen':
          return roadmapApi.reopen(organizationSlug, editor.record);
        case 'complete':
          return roadmapApi.complete(organizationSlug, editor.record, request.description);
        case 'cancel':
          return roadmapApi.cancel(organizationSlug, editor.record, request.reason);
      }
    },
    onSuccess: (record: Objective): Promise<void> => editor.replaceFromSavedRecord(record),
    meta: { errorDisplay: 'inline' },
  });
  const editor = useRecordEditor({
    initial,
    editable:
      !readOnly &&
      !action.isPending &&
      (initial.state === 'planned' || initial.state === 'in-progress'),
    queryKey: ['growth-objective', userId, organizationSlug, initial.slug],
    historyKey: ['growth-objective-history', userId, organizationSlug, initial.slug],
    valuesOf: (record: Objective) => ({ content: record.content }),
    saveRecord: (values, record) =>
      roadmapApi.saveObjective(organizationSlug, record.slug, values.content, record.version),
    loadRecord: () => roadmapApi.objective(organizationSlug, initial.slug),
    onSaved: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: ['growth-objectives', userId, organizationSlug] }),
        client.invalidateQueries({
          queryKey: ['growth-own-review', userId, organizationSlug, initial.slug],
        }),
      ]);
    },
  });
  const resetAction = action.reset;
  useEffect(() => {
    resetAction();
  }, [editor.values, resetAction]);
  useUnsavedChanges(action.isPending);
  return {
    ...editor,
    action,
    content: editor.values.content,
    update: (content: ObjectiveContent) => editor.form.setFieldValue('content', content),
    pending: action.isPending || editor.pending,
    reloading: editor.reload.isPending,
    error: editor.save.error ?? editor.reload.error ?? action.error,
    reload: () => {
      action.reset();
      editor.reload.mutate();
    },
  };
}

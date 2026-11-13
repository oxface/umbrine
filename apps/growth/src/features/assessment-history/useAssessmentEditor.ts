import { useEffect } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { assessmentApi, type Assessment } from './api';
export function useAssessmentEditor(organizationSlug: string, userId: string, initial: Assessment) {
  const client = useQueryClient();
  const action = useMutation({
    mutationFn: (reason: string | null): Promise<Assessment> =>
      reason === null
        ? assessmentApi.record(organizationSlug, editor.record)
        : assessmentApi.correct(organizationSlug, editor.record, reason),
    onSuccess: (record: Assessment): Promise<void> => editor.replaceFromSavedRecord(record),
    meta: { errorDisplay: 'inline' },
  });
  const editor = useRecordEditor({
    initial,
    editable: initial.state === 'draft' && !action.isPending,
    queryKey: ['growth-assessment', userId, organizationSlug, initial.slug],
    historyKey: ['growth-assessment-history', userId, organizationSlug, initial.slug],
    valuesOf: (record: Assessment) => ({ content: record.content }),
    saveRecord: (values, record) => assessmentApi.save(organizationSlug, record, values.content),
    loadRecord: () => assessmentApi.get(organizationSlug, initial.slug),
    onSaved: () =>
      client.invalidateQueries({ queryKey: ['growth-assessments', userId, organizationSlug] }),
  });
  const reset = action.reset;
  useEffect(() => {
    reset();
  }, [editor.values, reset]);
  useUnsavedChanges(action.isPending);
  return {
    ...editor,
    action,
    pending: editor.pending || action.isPending,
    error: editor.save.error ?? editor.reload.error ?? action.error,
  };
}

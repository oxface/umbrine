import { useEffect } from 'react';
import { useMutation, type QueryKey } from '@tanstack/react-query';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useHiringRecordEditor } from './useHiringRecordEditor';

export function useHiringRevisionEditor<
  R extends { version: string | number | bigint },
  V extends object,
>({
  publishRecord,
  reviseRecord,
  ...options
}: {
  initial: R;
  editable: boolean;
  queryKey: QueryKey;
  historyKey: QueryKey;
  valuesOf: (record: R) => V;
  saveRecord: (values: V, record: R) => Promise<R>;
  loadRecord: () => Promise<R>;
  publishRecord: (record: R) => Promise<R>;
  reviseRecord: (record: R) => Promise<R>;
  onSaved: (record: R) => Promise<unknown>;
}) {
  const publish = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (): Promise<R> => publishRecord(editor.record),
    onSuccess: (result: R): Promise<void> => editor.replaceFromSavedRecord(result),
  });
  const revise = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (): Promise<R> => reviseRecord(editor.record),
    onSuccess: (result: R): Promise<void> => editor.replaceFromSavedRecord(result),
  });
  const transitioning = publish.isPending || revise.isPending;
  const editor = useHiringRecordEditor({
    ...options,
    editable: options.editable && !transitioning,
  });
  const resetPublish = publish.reset;
  useEffect(() => {
    resetPublish();
  }, [editor.values, resetPublish]);
  useUnsavedChanges(transitioning);
  return {
    ...editor,
    publish,
    revise,
    pending: editor.pending || transitioning,
    editable: editor.editable && !editor.reload.isPending,
    error: editor.save.error ?? publish.error ?? revise.error ?? editor.reload.error,
  };
}

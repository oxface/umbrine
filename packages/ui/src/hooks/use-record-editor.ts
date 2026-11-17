import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useLayoutEffect, useState } from 'react';
import {
  replaceEqualDeep,
  useMutation,
  useQueryClient,
  type QueryKey,
} from '@tanstack/react-query';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
export function useRecordEditor<R extends { version: string | number | bigint }, V extends object>({
  initial,
  editable,
  queryKey,
  historyKey,
  valuesOf,
  saveRecord,
  loadRecord,
  onSaved,
}: {
  initial: R;
  editable: boolean;
  queryKey: QueryKey;
  historyKey: QueryKey;
  valuesOf: (record: R) => V;
  saveRecord: (values: V, record: R) => Promise<R>;
  loadRecord: () => Promise<R>;
  onSaved?: (record: R) => Promise<unknown>;
}) {
  const client = useQueryClient();
  const [record, setRecord] = useState(initial);
  const [saved, setSaved] = useState(() => valuesOf(initial));
  const [replacement, setReplacement] = useState(saved);
  const form = useForm({ defaultValues: replacement });
  const values = useSelector(form.store, (state) => state.values);
  // Apply an accepted snapshot before the browser can deliver another edit.
  useLayoutEffect(() => {
    form.reset(replacement);
  }, [form, replacement]);
  // Transport property order is not an edit. Arrays, including evidence order, remain significant.
  const dirty = replaceEqualDeep(saved, values) !== saved;
  const acknowledge = async (result: R) => {
    await client.cancelQueries({ queryKey });
    client.setQueryData(queryKey, result);
    setRecord(result);
    setSaved(valuesOf(result));
    await client.invalidateQueries({ queryKey: historyKey });
    await onSaved?.(result);
  };
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (snapshot: V) => saveRecord(snapshot, record),
    onSuccess: (result: R, snapshot: V) => {
      // Accept canonical server values only when the submitted fields have no newer edits.
      if (replaceEqualDeep(snapshot, form.state.values) === snapshot)
        setReplacement(valuesOf(result));
      return acknowledge(result);
    },
  });
  const replaceFromSavedRecord = async (result: R) => {
    setReplacement(valuesOf(result));
    await acknowledge(result);
    save.reset();
  };
  const reload = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: loadRecord,
    onSuccess: replaceFromSavedRecord,
  });
  const { mutate, isPending: saving, error } = save;
  useEffect(() => {
    if (!dirty || !editable || saving || error || reload.isPending) return;
    const timeout = window.setTimeout(() => mutate(values), 700);
    return () => window.clearTimeout(timeout);
  }, [dirty, editable, saving, error, reload.isPending, values, mutate]);
  useUnsavedChanges(dirty || saving || reload.isPending);
  if (
    initial !== record &&
    BigInt(initial.version) >= BigInt(record.version) &&
    !dirty &&
    !saving &&
    !error &&
    !reload.isPending
  ) {
    setRecord(initial);
    const next = valuesOf(initial);
    setSaved(next);
    setReplacement(next);
  }
  return {
    form,
    record,
    values,
    dirty,
    editable,
    pending: saving || reload.isPending,
    save,
    reload,
    retry: () => {
      save.reset();
      mutate(values);
    },
    acknowledgeSavedRecord: acknowledge,
    replaceFromSavedRecord,
  };
}

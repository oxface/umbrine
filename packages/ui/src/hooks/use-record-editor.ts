import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import {
  replaceEqualDeep,
  useMutation,
  useQueryClient,
  type QueryKey,
} from '@tanstack/react-query';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from './use-refresh-phase';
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
  const latestRecord = useRef(initial);
  useLayoutEffect(() => {
    if (BigInt(record.version) > BigInt(latestRecord.current.version))
      latestRecord.current = record;
  }, [record]);
  const [saved, setSaved] = useState(() => valuesOf(initial));
  const [replacement, setReplacement] = useState<{ values: V; expected?: V }>({ values: saved });
  const form = useForm({ defaultValues: replacement.values });
  const values = useSelector(form.store, (state) => state.values);
  // Apply an accepted snapshot before the browser can deliver another edit. An edit can still land
  // between the acceptance and this render, so compare with the submitted values here again.
  useLayoutEffect(() => {
    const { values: next, expected } = replacement;
    if (!expected || replaceEqualDeep(expected, form.state.values) === expected) form.reset(next);
  }, [form, replacement]);
  // Transport property order is not an edit. Arrays, including evidence order, remain significant.
  const dirty = replaceEqualDeep(saved, values) !== saved;
  const saveRefresh = useRefreshPhase();
  const reloadRefresh = useRefreshPhase();
  const acknowledge = async (result: R, expectedValues?: V, onAccepted?: () => void) => {
    if (BigInt(result.version) < BigInt(latestRecord.current.version)) return;
    await client.cancelQueries({ queryKey });
    // A later response may have been accepted while cancellation was settling.
    if (BigInt(result.version) < BigInt(latestRecord.current.version)) return;
    latestRecord.current = result;
    if (expectedValues && replaceEqualDeep(expectedValues, form.state.values) === expectedValues)
      setReplacement({ values: valuesOf(result), expected: expectedValues });
    client.setQueryData(queryKey, result);
    setRecord(result);
    setSaved(valuesOf(result));
    onAccepted?.();

    await client.invalidateQueries({ queryKey: historyKey });
    await onSaved?.(result);
  };
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (snapshot: V) => saveRecord(snapshot, record),
    onMutate: saveRefresh.newRun,
    // Accept canonical server values only when the submitted fields have no newer edits.
    onSuccess: (result: R, snapshot: V, run) =>
      acknowledge(result, snapshot, () => saveRefresh.enter(run)),
  });
  // Assistants start from saved fields; callers that intentionally discard a dirty draft
  // pass the values captured when that operation began.
  const replaceFromSavedRecord = async (result: R, snapshot: V = saved) => {
    await acknowledge(result, snapshot);
    save.reset();
  };
  const reload = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: loadRecord,
    onMutate: () => ({ snapshot: form.state.values }),
    onSuccess: async (result: R, _variables, run) => {
      await acknowledge(result, run.snapshot, () => reloadRefresh.enter(run));
      save.reset();
    },
  });
  const { mutate, isPending: saving, error } = save;
  useEffect(() => {
    if (!dirty || !editable || saving || error || reload.isPending) return;
    const timeout = window.setTimeout(() => mutate(values), 700);
    return () => window.clearTimeout(timeout);
  }, [dirty, editable, saving, error, reload.isPending, values, mutate]);
  // Refreshes after an accepted save or reload leave nothing to lose, unlike `pending` below.
  useUnsavedChanges(
    dirty ||
      (saving && !saveRefresh.isActive(save)) ||
      (reload.isPending && !reloadRefresh.isActive(reload)),
  );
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
    setReplacement({ values: next });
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
    acknowledgeSavedRecord: (result: R) => acknowledge(result),
    replaceFromSavedRecord,
  };
}

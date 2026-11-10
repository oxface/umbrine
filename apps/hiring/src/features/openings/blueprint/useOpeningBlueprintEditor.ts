import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useState } from 'react';
import { replaceEqualDeep, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { blueprintApi, type Blueprint, type BlueprintContent } from './api';
export function useOpeningBlueprintEditor(
  organizationSlug: string,
  initial: Blueprint,
  editable: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const [record, setRecord] = useState(initial);
  const form = useForm({ defaultValues: { content: initial.content, context: initial.context } });
  const values = useSelector(form.store, (state) => state.values);
  const [saved, setSaved] = useState(values);
  const [replacement, setReplacement] = useState(values);
  useEffect(() => {
    form.reset(replacement);
  }, [form, replacement]);
  const dirty = replaceEqualDeep(saved, values) !== saved;
  const key = ['opening-blueprint', account.user.id, organizationSlug, initial.openingSlug];
  const acknowledge = async (result: Blueprint) => {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData(key, result);
    setRecord(result);
    setSaved({ content: result.content, context: result.context });
    await client.invalidateQueries({
      queryKey: [
        'opening-blueprint-history',
        account.user.id,
        organizationSlug,
        initial.openingSlug,
      ],
    });
  };
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (snapshot: { content: BlueprintContent; context: string }) =>
      blueprintApi.save(organizationSlug, initial.openingSlug, {
        ...snapshot,
        expectedVersion: record.version,
        expectedSourceVersion: record.sourceVersion,
      }),
    onSuccess: acknowledge,
  });
  const replaceFromSavedRecord = async (result: Blueprint) => {
    await acknowledge(result);
    setReplacement({ content: result.content, context: result.context });
    save.reset();
  };
  const reload = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => blueprintApi.get(organizationSlug, initial.openingSlug),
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
    const next = { content: initial.content, context: initial.context };
    setSaved(next);
    setReplacement(next);
  }
  return {
    form,
    record,
    ...values,
    dirty,
    pending: saving || reload.isPending,
    editable,
    save,
    reload,
    update: (content: BlueprintContent) => form.setFieldValue('content', content),
    retry: () => {
      save.reset();
      mutate(values);
    },
    replaceFromSavedRecord,
  };
}
export type OpeningBlueprintEditor = ReturnType<typeof useOpeningBlueprintEditor>;

import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { openingsApi, type Opening, type OpeningDraft } from '../api';

export function useOpeningEditor(organizationSlug: string, initial: Opening, canMaintain: boolean) {
  const account = useAccount();
  const client = useQueryClient();
  const [record, setRecord] = useState(initial);
  const form = useForm({ defaultValues: { content: initial.draft } });
  const content = useSelector(form.store, (state) => state.values.content);
  const setContent = (value: OpeningDraft) => form.setFieldValue('content', value);
  const [saved, setSaved] = useState(content);
  const [replacement, setReplacement] = useState({ content });
  useEffect(() => {
    form.reset(replacement);
  }, [form, replacement]);
  const dirty = JSON.stringify(content) !== JSON.stringify(saved);
  const key = ['opening', account.user.id, organizationSlug, initial.slug];
  const recordSavedRevision = async (result: Opening) => {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData(key, result);
    const next = result.draft;
    setRecord(result);
    setSaved(next);
    await Promise.all([
      client.invalidateQueries({ queryKey: ['openings', account.user.id, organizationSlug] }),
      client.invalidateQueries({
        queryKey: ['opening-history', account.user.id, organizationSlug, initial.slug],
      }),
    ]);
  };
  const replaceFromSavedRecord = async (result: Opening) => {
    await recordSavedRevision(result);
    setContent(result.draft);
  };
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (request: {
      content: OpeningDraft;
      expectedVersion: Opening['version'];
      expectedSourceVersion: string;
    }) => openingsApi.saveDraft(organizationSlug, initial.slug, request),
    onSuccess: (result) => recordSavedRevision(result),
  });
  const reload = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => openingsApi.get(organizationSlug, initial.slug),
    onSuccess: async (result) => {
      await replaceFromSavedRecord(result);
      save.reset();
    },
  });
  const pending = save.isPending || reload.isPending;
  const { mutate, error: saveError } = save;
  useEffect(() => {
    if (!dirty || !canMaintain || !record.draft || pending || saveError) return;
    const timeout = window.setTimeout(
      () =>
        mutate({
          content,
          expectedVersion: record.version,
          expectedSourceVersion: record.sourceVersion,
        }),
      700,
    );
    return () => window.clearTimeout(timeout);
  }, [dirty, canMaintain, record, pending, saveError, content, mutate]);
  useUnsavedChanges(dirty || pending);
  if (
    initial !== record &&
    BigInt(initial.version) >= BigInt(record.version) &&
    !dirty &&
    !pending &&
    !saveError
  ) {
    const next = initial.draft;
    setRecord(initial);
    setReplacement({ content: next });
    setSaved(next);
  }

  return {
    form,
    replaceFromSavedRecord,
    record,
    content,
    dirty,
    pending,
    save,
    reload,
    editable: canMaintain,
    error: save.error ?? reload.error,
    update: (next: OpeningDraft) => {
      setContent(next);
    },
    retry: () => {
      save.reset();
      mutate({
        content,
        expectedVersion: record.version,
        expectedSourceVersion: record.sourceVersion,
      });
    },
  };
}
export type OpeningEditor = ReturnType<typeof useOpeningEditor>;

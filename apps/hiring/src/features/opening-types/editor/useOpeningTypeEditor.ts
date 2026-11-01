import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { openingTypesApi, type OpeningType, type OpeningTypeDraft } from '../api';

export function useOpeningTypeEditor(
  organizationSlug: string,
  initial: OpeningType,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const [record, setRecord] = useState(initial);
  const form = useForm({
    defaultValues: { content: (initial.draft ?? initial.published!).content },
  });
  const content = useSelector(form.store, (state) => state.values.content);
  const setContent = (value: OpeningTypeDraft) => form.setFieldValue('content', value);
  const [saved, setSaved] = useState(content);
  const [replacement, setReplacement] = useState({ content });
  useEffect(() => {
    form.reset(replacement);
  }, [form, replacement]);
  const dirty = JSON.stringify(content) !== JSON.stringify(saved);
  const key = ['opening-type', account.user.id, organizationSlug, initial.slug];
  const recordSavedRevision = async (result: OpeningType) => {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData(key, result);
    const next = (result.draft ?? result.published!).content;
    setRecord(result);
    setSaved(next);
    await Promise.all([
      client.invalidateQueries({ queryKey: ['opening-types', account.user.id, organizationSlug] }),
      client.invalidateQueries({
        queryKey: ['opening-type-history', account.user.id, organizationSlug, initial.slug],
      }),
    ]);
  };
  const replaceFromSavedRecord = async (result: OpeningType) => {
    await recordSavedRevision(result);
    setContent((result.draft ?? result.published!).content);
  };
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (request: { content: OpeningTypeDraft; expectedVersion: OpeningType['version'] }) =>
      openingTypesApi.saveDraft(organizationSlug, initial.slug, request),
    onSuccess: (result) => recordSavedRevision(result),
  });
  const publish = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => openingTypesApi.publish(organizationSlug, initial.slug, record.version),
    onSuccess: (result) => replaceFromSavedRecord(result),
  });
  const resetPublish = publish.reset;
  useEffect(() => {
    resetPublish();
  }, [content, resetPublish]);
  const revise = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => openingTypesApi.revise(organizationSlug, initial.slug, record.version),
    onSuccess: (result) => replaceFromSavedRecord(result),
  });
  const reload = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => openingTypesApi.get(organizationSlug, initial.slug),
    onSuccess: async (result) => {
      await replaceFromSavedRecord(result);
      save.reset();
      publish.reset();
      revise.reset();
    },
  });
  const pending = save.isPending || publish.isPending || revise.isPending || reload.isPending;
  const { mutate, error: saveError } = save;
  useEffect(() => {
    if (!dirty || !canMaintain || !record.draft || pending || saveError) return;
    const timeout = window.setTimeout(
      () => mutate({ content, expectedVersion: record.version }),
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
    const next = (initial.draft ?? initial.published!).content;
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
    publish,
    revise,
    reload,
    editable: canMaintain && record.draft !== null,
    error: save.error ?? publish.error ?? revise.error ?? reload.error,
    update: (next: OpeningTypeDraft) => {
      setContent(next);
      publish.reset();
    },
    retry: () => {
      save.reset();
      mutate({ content, expectedVersion: record.version });
    },
  };
}
export type OpeningTypeEditor = ReturnType<typeof useOpeningTypeEditor>;

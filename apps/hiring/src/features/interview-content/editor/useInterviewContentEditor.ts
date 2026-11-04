import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { api, type ContentItem, type Draft } from '../api';

const same = (left: Draft, right: Draft) => JSON.stringify(left) === JSON.stringify(right);
export function useInterviewContentEditor(
  organizationSlug: string,
  initial: ContentItem,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const [record, setRecord] = useState(initial);
  const current = record.draft ?? record.published!;
  const form = useForm({ defaultValues: { content: current.content, context: current.context } });
  const content = useSelector(form.store, (state) => state.values.content);
  const context = useSelector(form.store, (state) => state.values.context);
  const setContent = (value: Draft) => form.setFieldValue('content', value);
  const setContext = (value: string) => form.setFieldValue('context', value);
  const [saved, setSaved] = useState(current.content);
  const [savedContext, setSavedContext] = useState(current.context);
  const [replacement, setReplacement] = useState({
    content: current.content,
    context: current.context,
  });
  useEffect(() => {
    form.reset(replacement);
  }, [form, replacement]);
  const dirty = !same(content, saved) || context !== savedContext;
  const key = ['interview-content', account.user.id, organizationSlug, initial.slug];
  const invalidate = () =>
    Promise.all([
      client.invalidateQueries({
        queryKey: ['interview-content-list', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: ['interview-content-history', account.user.id, organizationSlug, initial.slug],
      }),
    ]);
  const recordSavedRevision = async (result: ContentItem) => {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData(key, result);
    const revision = result.draft ?? result.published!;
    setRecord(result);
    setSaved(revision.content);
    setSavedContext(revision.context);
    await invalidate();
  };
  const replaceFromSavedRecord = async (result: ContentItem) => {
    await recordSavedRevision(result);
    const revision = result.draft ?? result.published!;
    setContent(revision.content);
    setContext(revision.context);
  };
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (request: {
      content: Draft;
      context: string;
      expectedVersion: ContentItem['version'];
    }) => api.saveDraft(organizationSlug, initial.slug, request),
    onSuccess: (result) => recordSavedRevision(result),
  });
  const publish = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      api.publish(organizationSlug, initial.slug, record.version, record.sourceVersion),
    onSuccess: (result) => replaceFromSavedRecord(result),
  });
  const resetPublish = publish.reset;
  useEffect(() => {
    resetPublish();
  }, [content, context, resetPublish]);
  const revise = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.revise(organizationSlug, initial.slug, record.version),
    onSuccess: (result) => replaceFromSavedRecord(result),
  });
  const { mutate, isPending: saving, error: saveError } = save;
  useEffect(() => {
    if (
      !dirty ||
      !canMaintain ||
      !record.draft ||
      record.isArchived ||
      saving ||
      saveError ||
      publish.isPending ||
      revise.isPending
    )
      return;
    const timeout = window.setTimeout(
      () => mutate({ content, context, expectedVersion: record.version }),
      700,
    );
    return () => window.clearTimeout(timeout);
  }, [
    dirty,
    canMaintain,
    record,
    saving,
    saveError,
    publish.isPending,
    revise.isPending,
    content,
    context,
    mutate,
  ]);
  const pending = saving || publish.isPending || revise.isPending;
  useUnsavedChanges(dirty || pending);
  if (BigInt(initial.version) > BigInt(record.version) && !dirty && !pending && !saveError) {
    const revision = initial.draft ?? initial.published!;
    setRecord(initial);
    setReplacement({ content: revision.content, context: revision.context });
    setSaved(revision.content);
    setSavedContext(revision.context);
  }

  return {
    form,
    record,
    content,
    context,
    dirty,
    pending,
    save,
    publish,
    revise,
    editable: canMaintain && !record.isArchived && record.draft !== null,
    update: (draft: Draft) => {
      setContent(draft);
      publish.reset();
    },
    updateContext: (value: string) => {
      setContext(value);
      publish.reset();
    },
    retry: () => {
      save.reset();
      mutate({ content, context, expectedVersion: record.version });
    },
    replaceFromSavedRecord: (result: ContentItem) => {
      publish.reset();
      save.reset();
      return replaceFromSavedRecord(result);
    },
  };
}
export type InterviewContentEditor = ReturnType<typeof useInterviewContentEditor>;

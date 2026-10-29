import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { api, type Criterion, type Draft } from '../api';

const same = (left: Draft, right: Draft) => JSON.stringify(left) === JSON.stringify(right);
export function useCriterionEditor(
  organizationSlug: string,
  initial: Criterion,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const [record, setRecord] = useState(initial);
  const current = record.draft ?? record.published!;
  const [content, setContent] = useState(current.content);
  const [context, setContext] = useState(current.context);
  const [saved, setSaved] = useState(current.content);
  const [savedContext, setSavedContext] = useState(current.context);
  const dirty = !same(content, saved) || context !== savedContext;
  const key = ['criterion', account.user.id, organizationSlug, initial.slug];
  const invalidate = () =>
    Promise.all([
      client.invalidateQueries({ queryKey: ['criteria', account.user.id, organizationSlug] }),
      client.invalidateQueries({
        queryKey: ['criterion-history', account.user.id, organizationSlug, initial.slug],
      }),
    ]);
  const accept = async (result: Criterion, replace: boolean) => {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData(key, result);
    const revision = result.draft ?? result.published!;
    setRecord(result);
    setSaved(revision.content);
    setSavedContext(revision.context);
    if (replace) {
      setContent(revision.content);
      setContext(revision.context);
    }
    await invalidate();
  };
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (request: {
      content: Draft;
      context: string;
      expectedVersion: Criterion['version'];
    }) => api.save(organizationSlug, initial.slug, request, account.csrfToken),
    onSuccess: (result) => accept(result, false),
  });
  const publish = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      api.publish(organizationSlug, initial.slug, record.version, account.csrfToken),
    onSuccess: (result) => accept(result, true),
  });
  const revise = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.revise(organizationSlug, initial.slug, record.version, account.csrfToken),
    onSuccess: (result) => accept(result, true),
  });
  const { mutate, isPending: saving, error: saveError } = save;
  useEffect(() => {
    if (
      !dirty ||
      !canMaintain ||
      !record.draft ||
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
    setContent(revision.content);
    setSaved(revision.content);
    setContext(revision.context);
    setSavedContext(revision.context);
  }
  return {
    record,
    content,
    context,
    dirty,
    pending,
    save,
    publish,
    revise,
    editable: canMaintain && record.draft !== null,
    error: save.error ?? publish.error ?? revise.error,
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
    accept: (result: Criterion) => {
      publish.reset();
      save.reset();
      return accept(result, true);
    },
  };
}
export type CriterionEditor = ReturnType<typeof useCriterionEditor>;

import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { openingWorkflowKey } from '../../workflows/api';
import { openingsApi, type Opening, type OpeningDraft } from '../api';
import type { components } from '@umbrine/api-client/schema';

export function useOpeningEditor(
  organizationSlug: string,
  openingSlug: string,
  initial: Opening,
  canMaintain: boolean,
) {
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
  const key = ['opening', account.user.id, organizationSlug, openingSlug];
  const recordSavedRevision = async (result: Opening) => {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData(key, result);
    const next = result.draft;
    setRecord(result);
    setSaved(next);
    await Promise.all([
      client.invalidateQueries({
        queryKey: openingWorkflowKey(account.user.id, organizationSlug, openingSlug),
      }),
      client.invalidateQueries({
        queryKey: ['opening-blueprint', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({ queryKey: ['openings', account.user.id, organizationSlug] }),
      client.invalidateQueries({
        queryKey: ['opening-preparation', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: ['opening-history', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: ['opening-interviewer-pool', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: ['interviewer-candidates', account.user.id, organizationSlug],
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
    }) => openingsApi.saveDraft(organizationSlug, openingSlug, request),
    onSuccess: (result) => recordSavedRevision(result),
  });
  const reload = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => openingsApi.get(organizationSlug, openingSlug),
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
    changeCriterionRevision: (
      source: components['schemas']['OpeningCriterionSource'],
      revision: number,
    ) => {
      if (!source.isInherited) {
        setContent({
          ...content,
          additionalCriteria: content.additionalCriteria.map((item) =>
            item.criterionSlug === source.criterionSlug ? { ...item, revision } : item,
          ),
        });
        return;
      }
      const current = content.requirements.find(
        (item) => item.criterionSlug === source.criterionSlug,
      ) ?? {
        criterionSlug: source.criterionSlug,
        targetLevelKey: null,
        priority: null,
        assessmentNotes: '',
        isExcluded: false,
        revisionOverride: null,
      };
      setContent({
        ...content,
        requirements: [
          ...content.requirements.filter((item) => item.criterionSlug !== source.criterionSlug),
          { ...current, revisionOverride: revision },
        ],
      });
    },
    resetCriterionRevision: (criterionSlug: string) =>
      setContent({
        ...content,
        requirements: content.requirements.map((item) =>
          item.criterionSlug === criterionSlug ? { ...item, revisionOverride: null } : item,
        ),
      }),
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

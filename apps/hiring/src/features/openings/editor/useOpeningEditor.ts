import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { replaceEqualDeep, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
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
  const latestRecord = useRef(initial);
  useLayoutEffect(() => {
    if (BigInt(record.version) > BigInt(latestRecord.current.version))
      latestRecord.current = record;
  }, [record]);
  const [saved, setSaved] = useState(initial.draft);
  const [replacement, setReplacement] = useState<{
    values: { content: OpeningDraft };
    expected?: OpeningDraft;
  }>({ values: { content: initial.draft } });
  const form = useForm({ defaultValues: replacement.values });
  const content = useSelector(form.store, (state) => state.values.content);
  const setContent = (value: OpeningDraft) => form.setFieldValue('content', value);
  // An edit can still land between the acceptance and this render, so compare here again.
  useLayoutEffect(() => {
    const { values, expected } = replacement;
    if (!expected || replaceEqualDeep(expected, form.state.values.content) === expected)
      form.reset(values);
  }, [form, replacement]);
  const dirty = replaceEqualDeep(saved, content) !== saved;
  const key = ['opening', account.user.id, organizationSlug, openingSlug];
  const saveRefresh = useRefreshPhase();
  const reloadRefresh = useRefreshPhase();
  const recordSavedRevision = async (
    result: Opening,
    snapshot?: OpeningDraft,
    onAccepted?: () => void,
  ) => {
    if (BigInt(result.version) < BigInt(latestRecord.current.version)) return;
    await client.cancelQueries({ queryKey: key });
    if (BigInt(result.version) < BigInt(latestRecord.current.version)) return;
    latestRecord.current = result;
    if (snapshot && replaceEqualDeep(snapshot, form.state.values.content) === snapshot)
      setReplacement({ values: { content: result.draft }, expected: snapshot });
    client.setQueryData(key, result);
    const next = result.draft;
    setRecord(result);
    setSaved(next);
    onAccepted?.();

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
  const replaceFromSavedRecord = async (result: Opening, snapshot: OpeningDraft) => {
    // Apply may finish after another edit; acknowledge without discarding that edit.
    await recordSavedRevision(result, snapshot);
  };
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (request: {
      content: OpeningDraft;
      expectedVersion: Opening['version'];
      expectedSourceVersion: string;
    }) => openingsApi.saveDraft(organizationSlug, openingSlug, request),
    onMutate: saveRefresh.newRun,
    onSuccess: (result, request, run) =>
      recordSavedRevision(result, request.content, () => saveRefresh.enter(run)),
  });
  const reload = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => openingsApi.get(organizationSlug, openingSlug),
    onMutate: () => ({ snapshot: form.state.values.content }),
    onSuccess: async (result, _variables, run) => {
      await recordSavedRevision(result, run.snapshot, () => reloadRefresh.enter(run));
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
  // Refreshes after an accepted save or reload leave nothing to lose, so only `pending` covers them.
  useUnsavedChanges(
    dirty ||
      (save.isPending && !saveRefresh.isActive(save)) ||
      (reload.isPending && !reloadRefresh.isActive(reload)),
  );
  if (
    initial !== record &&
    BigInt(initial.version) >= BigInt(record.version) &&
    !dirty &&
    !pending &&
    !saveError
  ) {
    const next = initial.draft;
    setRecord(initial);
    setReplacement({ values: { content: next } });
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

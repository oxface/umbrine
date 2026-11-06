import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { api, type Batch, type Kind } from '../api';
import { batchesApi } from './api';

export type BatchGenerationSettings = {
  revision: number;
  count: number;
  kind: Kind;
  notes: string;
  technologyContext: string;
};
export function useInterviewContentBatch(
  organizationSlug: string,
  criterionSlug: string,
  enabled: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const queryKey = ['interview-content-batch', account.user.id, organizationSlug, criterionSlug];
  const [fresh, setFresh] = useState(false);
  const query = useQuery({
    queryKey,
    queryFn: async () => (await batchesApi.latest(organizationSlug, criterionSlug)) ?? null,
    enabled,
    refetchInterval: 10000,
    meta: { errorDisplay: 'inline' },
  });
  const status = useQuery({
    queryKey: ['interview-content-assistance', account.user.id, organizationSlug],
    queryFn: () => api.getAssistanceStatus(organizationSlug),
    enabled,
    meta: { errorDisplay: 'inline' },
  });
  const batch = fresh ? null : query.data;
  const received = async (result: Batch) => {
    await client.cancelQueries({ queryKey });
    client.setQueryData(queryKey, result);
    setFresh(false);
  };
  const refreshLibrary = async (result: Batch) => {
    await received(result);
    await Promise.all([
      client.invalidateQueries({
        queryKey: ['interview-content-list', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: ['interview-content-exclusions', account.user.id, organizationSlug],
      }),
    ]);
  };
  const generate = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: ({
      instruction,
      settings,
    }: {
      instruction: string;
      settings: BatchGenerationSettings;
    }) =>
      batch?.status === 'review'
        ? batchesApi.refine(organizationSlug, batch.id, batch.version, instruction)
        : batchesApi.generate(organizationSlug, { criterionSlug, ...settings, instruction }),
    onSuccess: received,
    onError: () => client.invalidateQueries({ queryKey }),
  });
  const apply = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (indices: number[]) => {
      if (!batch) throw new Error('No batch is available.');
      return batchesApi.apply(organizationSlug, batch.id, batch.version, indices);
    },
    onSuccess: refreshLibrary,
    onError: () => client.invalidateQueries({ queryKey }),
  });
  const discard = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => {
      if (!batch) throw new Error('No batch is available.');
      return batchesApi.discard(organizationSlug, batch.id, batch.version);
    },
    onSuccess: refreshLibrary,
    onError: () => client.invalidateQueries({ queryKey }),
  });
  const pending = generate.isPending || apply.isPending || discard.isPending;
  useUnsavedChanges(pending);
  return {
    batch,
    loading: query.isPending,
    pending,
    available: status.data?.isAvailable ?? false,
    error: generate.error ?? apply.error ?? discard.error ?? query.error ?? status.error,
    send: (instruction: string, settings: BatchGenerationSettings) => {
      apply.reset();
      discard.reset();
      return generate.mutateAsync({ instruction, settings });
    },
    apply: (indices: number[]) => {
      generate.reset();
      discard.reset();
      apply.mutate(indices);
    },
    discard: () => {
      generate.reset();
      apply.reset();
      discard.mutate();
    },
    startFresh: () => {
      setFresh(true);
      generate.reset();
      apply.reset();
      discard.reset();
    },
  };
}

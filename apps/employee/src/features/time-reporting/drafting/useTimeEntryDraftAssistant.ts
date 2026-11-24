import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { timeReportingQueryKey } from '@umbrine/time-reporting-work';
import { timeEntryDraftApi, type DraftWorkspace } from './api';

type DraftVersion = NonNullable<DraftWorkspace['conversation']>['version'];

export function useTimeEntryDraftAssistant(
  path: { organizationSlug: string; month: string },
  onApplied: () => void,
) {
  const { user } = useAccount();
  const client = useQueryClient();
  const reportingKey = timeReportingQueryKey(user.id, path.organizationSlug);
  const key = [...reportingKey, 'draft-assistant', path.month];
  const [fresh, setFresh] = useState(false);
  const [selection, setSelection] = useState<{ version: DraftVersion; rows: number[] }>();
  const [accessRefused, setAccessRefused] = useState(false);
  const query = useQuery({
    queryKey: key,
    queryFn: () => timeEntryDraftApi.get(path),
    enabled: !accessRefused,
    refetchOnMount: 'always',
    meta: { errorDisplay: 'inline' },
  });
  const workspace =
    query.isFetchedAfterMount && !query.error && !accessRefused ? query.data : undefined;
  const saved = workspace?.conversation;
  const conversation = fresh ? null : saved;
  const selected = selection && selection.version === conversation?.version ? selection.rows : [];

  function receive(result: DraftWorkspace) {
    client.setQueryData(key, result);
    setFresh(false);
    setSelection(undefined);
  }

  function reconcile(error: Error) {
    if (!(error instanceof ApiError)) return;
    if ([401, 403, 404].includes(error.status)) {
      setAccessRefused(true);
      client.removeQueries({ queryKey: key });
    } else if (error.status === 409) {
      setSelection(undefined);
      void client.invalidateQueries({ queryKey: key });
    }
  }

  const send = useMutation({
    mutationFn: (instruction: string) =>
      timeEntryDraftApi.send(path, {
        instruction,
        expectedVersion: saved?.version ?? null,
        startFresh: fresh || Boolean(saved?.isStale),
      }),
    onSuccess: receive,
    onError: reconcile,
    meta: { errorDisplay: 'inline' },
  });
  const apply = useMutation({
    mutationFn: (version: DraftVersion) =>
      timeEntryDraftApi.apply(path, {
        expectedVersion: version,
        selectedRows: selected,
      }),
    onSuccess: async (result) => {
      receive(result);
      await client.invalidateQueries({ queryKey: reportingKey });
      onApplied();
    },
    onError: reconcile,
    meta: { errorDisplay: 'inline' },
  });
  const discard = useMutation({
    mutationFn: (version: DraftVersion) =>
      timeEntryDraftApi.discard(path, { expectedVersion: version }),
    onSuccess: receive,
    onError: reconcile,
    meta: { errorDisplay: 'inline' },
  });

  return {
    query,
    available: workspace?.isConfigured ?? false,
    conversation,
    selected,
    toggle: (index: number, checked: boolean) => {
      if (!conversation?.proposal) return;
      setSelection({
        version: conversation.version,
        rows: checked ? [...selected, index] : selected.filter((item) => item !== index),
      });
    },
    send,
    apply,
    discard,
    blocked: accessRefused || !workspace || query.isFetching,
    startFresh: () => {
      setFresh(true);
      setSelection(undefined);
      send.reset();
      apply.reset();
      discard.reset();
    },
  };
}

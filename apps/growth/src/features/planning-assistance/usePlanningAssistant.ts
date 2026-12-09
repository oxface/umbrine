import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type { Requirement } from '../roadmap/api';
import {
  planningApi,
  type DraftTarget,
  type PlanningApplication,
  type PlanningConversation,
  type PlanningVersion,
} from './api';

export function usePlanningAssistant({
  organizationSlug,
  userId,
  target,
  version,
  selectedRequirements,
  onApplied,
}: {
  organizationSlug: string;
  userId: string;
  target: DraftTarget;
  version: PlanningVersion;
  selectedRequirements: Requirement[];
  onApplied: (result: PlanningApplication) => Promise<unknown>;
}) {
  const client = useQueryClient();
  const [refusalObserved, setAccessRefused] = useState(false);
  const [newConversationRequested, setNewConversationRequested] = useState(false);
  const [selection, setSelection] = useState<{
    proposal: PlanningConversation['proposal'];
    items: number[];
  } | null>(null);
  const key = [
    'growth-planning-assistance',
    userId,
    organizationSlug,
    target.kind,
    target.roadmapId,
    target.skillSlug,
    target.profileSlug,
  ];
  const latestKey = [...key, 'latest', version];
  const assistanceStatusQuery = useQuery({
    queryKey: [...key, 'status'],
    queryFn: () => planningApi.status(organizationSlug, target),
    enabled: !refusalObserved,
    refetchOnMount: 'always',
    meta: { errorDisplay: 'inline' },
  });
  const conversationQuery = useQuery({
    queryKey: latestKey,
    queryFn: () => planningApi.latest(organizationSlug, target),
    enabled: !refusalObserved,
    refetchOnMount: 'always',
    meta: { errorDisplay: 'inline' },
  });
  const refused = (error: unknown) =>
    !!error &&
    typeof error === 'object' &&
    'status' in error &&
    [401, 403, 404].includes(Number(error.status));
  const accessRefused =
    refusalObserved || refused(assistanceStatusQuery.error) || refused(conversationQuery.error);
  if (accessRefused && !refusalObserved) setAccessRefused(true);
  const clearProtected = (error: unknown) => {
    if (refused(error)) setAccessRefused(true);
  };
  useEffect(() => {
    if (!refusalObserved) return;
    const queryKey = ['growth-planning-assistance', userId, organizationSlug];
    void client.cancelQueries({ queryKey }).then(() => client.removeQueries({ queryKey }));
    // The owning record must recheck live account/person/permission admission as well.
    void client.invalidateQueries({
      predicate: (query) => query.queryKey[1] === userId && query.queryKey[2] === organizationSlug,
    });
  }, [client, refusalObserved, userId, organizationSlug]);
  const conversation =
    accessRefused || newConversationRequested || !conversationQuery.isFetchedAfterMount
      ? null
      : conversationQuery.data;
  const selectionChanged =
    target.kind === 'Objectives' &&
    !!conversation &&
    JSON.stringify(conversation.selectedRequirements) !== JSON.stringify(selectedRequirements);
  const acceptConversation = (result: PlanningConversation) => {
    client.setQueryData(latestKey, result);
    setNewConversationRequested(false);
    setSelection(null);
  };
  const send = useMutation({
    mutationFn: (instruction: string) =>
      conversation?.status === 'review' && !selectionChanged
        ? planningApi.refine(organizationSlug, conversation.id, {
            expectedVersion: conversation.version,
            instruction,
          })
        : planningApi.generate(organizationSlug, {
            target,
            expectedTargetVersion: version,
            selectedRequirements,
            instruction,
          }),
    onSuccess: acceptConversation,
    onError: (error: Error) => {
      clearProtected(error);
      // A failed turn is retained with a new version; refetch so the next send uses it.
      void client.invalidateQueries({ queryKey: latestKey });
    },
    meta: { errorDisplay: 'inline' },
  });
  const selectedItems =
    selection?.proposal === conversation?.proposal ? (selection?.items ?? []) : [];
  const apply = useMutation({
    mutationFn: () =>
      planningApi.apply(organizationSlug, conversation!.id, {
        expectedVersion: conversation!.version,
        expectedTargetVersion: version,
        selectedItems,
      }),
    onSuccess: async (result) => {
      await onApplied(result);
      setNewConversationRequested(true);
      setSelection(null);
      await client.invalidateQueries({ queryKey: key });
    },
    onError: (error: Error) => clearProtected(error),
    meta: { errorDisplay: 'inline' },
  });
  const discard = useMutation({
    mutationFn: () =>
      planningApi.discard(organizationSlug, conversation!.id, conversation!.version),
    onSuccess: () => client.invalidateQueries({ queryKey: key }),
    onError: (error: Error) => clearProtected(error),
    meta: { errorDisplay: 'inline' },
  });
  return {
    assistanceStatusQuery,
    conversationQuery,
    conversation,
    selectionChanged,
    accessRefused,
    send,
    apply,
    discard,
    selectedItems,
    setSelectedItems: (items: number[]) =>
      setSelection({ proposal: conversation?.proposal ?? null, items }),
    startFresh: () => {
      setNewConversationRequested(true);
      setSelection(null);
      send.reset();
      apply.reset();
      discard.reset();
    },
  };
}

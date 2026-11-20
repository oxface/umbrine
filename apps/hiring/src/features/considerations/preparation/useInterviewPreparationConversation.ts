import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import {
  preparationConversationApi as api,
  type InterviewPreparationConversation as Conversation,
} from './conversationApi';
import type { InterviewPreparationEditor } from './useInterviewPreparationEditor';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function useInterviewPreparationConversation(
  organizationSlug: string,
  editor: InterviewPreparationEditor,
  canMaintain: boolean,
  requestedParticipants: string[] | null,
) {
  const account = useAccount();
  const client = useQueryClient();
  const slug = editor.record.considerationSlug;
  const activityKey = Number(editor.record.activityKey ?? 0);
  const conversationQueryKey = [
    'interview-preparation-conversation',
    account.user.id,
    organizationSlug,
    slug,
    activityKey,
  ];
  const [newConversationRequested, setNewConversationRequested] = useState(false);
  const assistanceStatusQuery = useQuery({
    queryKey: ['interview-preparation-assistance', account.user.id, organizationSlug],
    queryFn: () => api.getAssistanceStatus(organizationSlug),
    enabled: canMaintain,
    meta: { errorDisplay: 'inline' },
  });
  const conversationQuery = useQuery({
    queryKey: conversationQueryKey,
    queryFn: async () =>
      (await api.getLatestConversation(organizationSlug, slug, activityKey)) ?? null,
    enabled: canMaintain,
    refetchInterval: 10000,
    meta: { errorDisplay: 'inline' },
  });
  const conversation = newConversationRequested ? null : conversationQuery.data;
  const participantIds =
    requestedParticipants ??
    conversation?.participantIds ??
    [...new Set(editor.record.sections.flatMap((x) => x.selection.participantIds))].filter((id) =>
      editor.record.pool.members.some((x) => x.personId === id && x.isActive),
    );
  const generateOrRefine = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: (instruction: string) =>
      conversation?.status === 'review'
        ? api.refineProposal(
            organizationSlug,
            slug,
            conversation.id,
            {
              instruction,
              participantIds,
              expectedVersion: editor.record.version,
              conversationVersion: conversation.version,
            },
            activityKey,
          )
        : api.generateProposal(
            organizationSlug,
            slug,
            {
              instruction,
              participantIds,
              expectedVersion: editor.record.version,
            },
            activityKey,
          ),
    onSuccess: (result: Conversation) => {
      client.setQueryData(conversationQueryKey, result);
      setNewConversationRequested(false);
    },
    onError: () => client.invalidateQueries({ queryKey: conversationQueryKey }),
  });
  const apply = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => {
      if (!conversation) throw new Error('No proposal is available.');
      return api.applyProposal(
        organizationSlug,
        slug,
        conversation.id,
        {
          expectedVersion: editor.record.version,
          conversationVersion: conversation.version,
        },
        activityKey,
      );
    },
    onSuccess: async (result) => {
      await editor.replaceFromSavedRecord(result);
      await client.invalidateQueries({ queryKey: conversationQueryKey });
    },
  });
  const discard = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => {
      if (!conversation) throw new Error('No proposal is available.');
      return api.discardProposal(
        organizationSlug,
        slug,
        conversation.id,
        conversation.version,
        activityKey,
      );
    },
    onSuccess: (result) => client.setQueryData(conversationQueryKey, result),
  });
  const pending = generateOrRefine.isPending || apply.isPending || discard.isPending;
  useUnsavedChanges(pending);
  return {
    participantIds,
    conversation,
    pending,
    available: assistanceStatusQuery.data?.isAvailable ?? false,
    stale:
      conversation?.status === 'review' &&
      (conversation.isStale || String(conversation.inputVersion) !== String(editor.record.version)),
    error:
      generateOrRefine.error ??
      apply.error ??
      discard.error ??
      conversationQuery.error ??
      assistanceStatusQuery.error,
    send: generateOrRefine.mutateAsync,
    apply: () => apply.mutate(),
    discard: () => discard.mutate(),
    startFresh: () => {
      setNewConversationRequested(true);
      generateOrRefine.reset();
      apply.reset();
      discard.reset();
    },
  };
}

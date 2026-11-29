import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { openingsApi as api, type OpeningConversation as Conversation } from '../api';
import type { OpeningEditor } from './useOpeningEditor';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function useOpeningConversation(
  organizationSlug: string,
  editor: OpeningEditor,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const slug = editor.record.slug;
  const conversationQueryKey = ['opening-conversation', account.user.id, organizationSlug, slug];
  const [newConversationRequested, setNewConversationRequested] = useState(false);
  const assistanceStatusQuery = useQuery({
    queryKey: ['opening-assistance', account.user.id, organizationSlug],
    queryFn: () => api.getAssistanceStatus(organizationSlug),
    enabled: canMaintain,
    meta: { errorDisplay: 'inline' },
  });
  const conversationQuery = useQuery({
    queryKey: conversationQueryKey,
    queryFn: async () => (await api.getLatestConversation(organizationSlug, slug)) ?? null,
    enabled: canMaintain,
    meta: { errorDisplay: 'inline' },
  });
  const conversation = newConversationRequested ? null : conversationQuery.data;
  const generateOrRefine = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: (instruction: string) =>
      conversation?.status === 'review' || conversation?.status === 'applied'
        ? api.refineProposal(organizationSlug, slug, conversation.id, {
            instruction,
            expectedVersion: editor.record.version,
            expectedSourceVersion: editor.record.sourceVersion,
            conversationVersion: conversation.version,
          })
        : api.generateProposal(organizationSlug, slug, {
            instruction,
            expectedVersion: editor.record.version,
            expectedSourceVersion: editor.record.sourceVersion,
          }),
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
      return api.applyProposal(organizationSlug, slug, conversation.id, {
        expectedVersion: editor.record.version,
        conversationVersion: conversation.version,
      });
    },
    onMutate: () => editor.form.state.values.content,
    onSuccess: async (result, _variables, snapshot) => {
      await editor.replaceFromSavedRecord(result, snapshot!);
      await client.invalidateQueries({ queryKey: conversationQueryKey });
    },
  });
  const discard = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => {
      if (!conversation) throw new Error('No proposal is available.');
      return api.discardProposal(organizationSlug, slug, conversation.id, conversation.version);
    },
    onSuccess: (result) => client.setQueryData(conversationQueryKey, result),
  });
  const pending = generateOrRefine.isPending || apply.isPending || discard.isPending;
  useUnsavedChanges(pending);
  return {
    conversation,
    pending,
    available: assistanceStatusQuery.data?.isAvailable ?? false,
    stale:
      conversation?.status === 'review' &&
      (String(conversation.inputVersion) !== String(editor.record.version) ||
        conversation.sourceVersion !== editor.record.sourceVersion),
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

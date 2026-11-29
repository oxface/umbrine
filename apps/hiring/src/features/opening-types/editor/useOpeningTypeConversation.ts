import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { openingTypesApi as api, type TypeConversation as Conversation } from '../api';
import type { OpeningTypeEditor } from './useOpeningTypeEditor';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function useOpeningTypeConversation(
  organizationSlug: string,
  editor: OpeningTypeEditor,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const slug = editor.record.slug;
  const conversationQueryKey = [
    'opening-type-conversation',
    account.user.id,
    organizationSlug,
    slug,
  ];
  const [newConversationRequested, setNewConversationRequested] = useState(false);
  const assistanceStatusQuery = useQuery({
    queryKey: ['opening-type-assistance', account.user.id, organizationSlug],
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
            conversationVersion: conversation.version,
          })
        : api.generateProposal(organizationSlug, slug, {
            instruction,
            expectedVersion: editor.record.version,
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
    onMutate: () => editor.form.state.values,
    onSuccess: async (result, _variables, snapshot) => {
      await editor.replaceFromSavedRecord(result, snapshot!);
      await Promise.all([
        client.invalidateQueries({ queryKey: ['criteria', account.user.id, organizationSlug] }),
        client.invalidateQueries({ queryKey: ['criterion', account.user.id, organizationSlug] }),
        client.invalidateQueries({
          queryKey: ['criterion-picker', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({ queryKey: conversationQueryKey }),
      ]);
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
      String(conversation.inputVersion) !== String(editor.record.version),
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

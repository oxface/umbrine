import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { api, type Conversation, type Scope } from '../api';
import type { CriterionEditor } from './useCriterionEditor';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function useCriterionConversation(
  organizationSlug: string,
  editor: CriterionEditor,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const slug = editor.record.slug;
  const key = ['criterion-conversation', account.user.id, organizationSlug, slug];
  const [fresh, setFresh] = useState(false);
  const [scope, setScope] = useState<Scope>(1);
  const status = useQuery({
    queryKey: ['criterion-assistance', account.user.id, organizationSlug],
    queryFn: () => api.assistance(organizationSlug),
    enabled: canMaintain,
    meta: { errorDisplay: 'inline' },
  });
  const query = useQuery({
    queryKey: key,
    queryFn: async () => (await api.conversation(organizationSlug, slug)) ?? null,
    enabled: canMaintain,
    meta: { errorDisplay: 'inline' },
  });
  const conversation = fresh ? null : query.data;
  const write = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: (instruction: string) =>
      conversation?.status === 'review'
        ? api.refine(
            organizationSlug,
            slug,
            conversation.id,
            {
              instruction,
              scope,
              expectedVersion: editor.record.version,
              conversationVersion: conversation.version,
            },
            account.csrfToken,
          )
        : api.generate(
            organizationSlug,
            slug,
            { instruction, scope, expectedVersion: editor.record.version },
            account.csrfToken,
          ),
    onSuccess: (result: Conversation) => {
      client.setQueryData(key, result);
      setFresh(false);
    },
    onError: () => client.invalidateQueries({ queryKey: key }),
  });
  const apply = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => {
      if (!conversation) throw new Error('No proposal is available.');
      return api.adopt(
        organizationSlug,
        slug,
        conversation.id,
        { expectedVersion: editor.record.version, conversationVersion: conversation.version },
        account.csrfToken,
      );
    },
    onSuccess: async (result) => {
      await editor.accept(result);
      await client.invalidateQueries({ queryKey: key });
    },
  });
  const discard = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => {
      if (!conversation) throw new Error('No proposal is available.');
      return api.discard(
        organizationSlug,
        slug,
        conversation.id,
        conversation.version,
        account.csrfToken,
      );
    },
    onSuccess: (result) => client.setQueryData(key, result),
  });
  const pending = write.isPending || apply.isPending || discard.isPending;
  useUnsavedChanges(pending);
  return {
    conversation,
    scope,
    setScope,
    pending,
    available: status.data?.isAvailable ?? false,
    stale:
      conversation?.status === 'review' &&
      String(conversation.inputVersion) !== String(editor.record.version),
    error: write.error ?? apply.error ?? discard.error ?? query.error ?? status.error,
    send: write.mutateAsync,
    apply: () => apply.mutate(),
    discard: () => discard.mutate(),
    startFresh: () => {
      setFresh(true);
      write.reset();
      apply.reset();
      discard.reset();
    },
  };
}

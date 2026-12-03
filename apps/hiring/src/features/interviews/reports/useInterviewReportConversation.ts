import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { reportApi as api, type InterviewReportConversation as Conversation } from './api';
import type { InterviewReportEditor } from './useInterviewReportEditor';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { components } from '@umbrine/api-client/schema';

type RefinementScope = components['schemas']['InterviewReportRefinementScope'];
type DraftTurn =
  | { kind: 'generate'; request: components['schemas']['GenerateInterviewReportProposal'] }
  | {
      kind: 'refine';
      conversationId: string;
      request: components['schemas']['RefineInterviewReportProposal'];
    };

export function useInterviewReportConversation(
  organizationSlug: string,
  editor: InterviewReportEditor,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const slug = editor.record.interviewSlug;
  const conversationQueryKey = [
    'interview-report-conversation',
    account.user.id,
    organizationSlug,
    slug,
  ];
  const [newConversationRequested, setNewConversationRequested] = useState(false);
  const [scope, setScope] = useState<RefinementScope>('General');
  const assistanceStatusQuery = useQuery({
    queryKey: ['interview-report-assistance', account.user.id, organizationSlug],
    queryFn: () => api.getAssistanceStatus(organizationSlug),
    enabled: canMaintain,
    meta: { errorDisplay: 'inline' },
  });
  const conversationQuery = useQuery({
    queryKey: conversationQueryKey,
    queryFn: async () => (await api.getLatestConversation(organizationSlug, slug)) ?? null,
    enabled: canMaintain,
    refetchInterval: 10000,
    meta: { errorDisplay: 'inline' },
  });
  const conversation = newConversationRequested ? null : conversationQuery.data;
  const stale =
    conversation?.status === 'review' &&
    (conversation.isStale || String(conversation.inputVersion) !== String(editor.record.version));
  const canRefineLayout =
    conversation?.status === 'review' && !stale && !editor.record.isSourceChanged;
  const layoutSendBlocked = scope !== 'General' && !canRefineLayout;

  const generateOrRefine = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: (turn: DraftTurn) =>
      turn.kind === 'refine'
        ? api.refineProposal(organizationSlug, slug, turn.conversationId, turn.request)
        : api.generateProposal(organizationSlug, slug, turn.request),
    onSuccess: (result: Conversation) => {
      client.setQueryData(conversationQueryKey, result);
      setNewConversationRequested(false);
      setScope('General');
    },
    onError: () => client.invalidateQueries({ queryKey: conversationQueryKey }),
  });
  const send = async (instruction: string) => {
    if (layoutSendBlocked) throw new Error('Layout-only refinement is unavailable.');

    const request = { instruction, expectedVersion: editor.record.version };
    // Capture the operation and concurrency tokens at submission, not when a queued mutation runs.
    return generateOrRefine.mutateAsync(
      conversation?.status === 'review'
        ? {
            kind: 'refine',
            conversationId: conversation.id,
            request: { ...request, conversationVersion: conversation.version, scope },
          }
        : { kind: 'generate', request },
    );
  };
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
    layoutSendBlocked,
    scope,
    setScope,
    pending,
    available: assistanceStatusQuery.data?.isAvailable ?? false,
    stale,
    error:
      generateOrRefine.error ??
      apply.error ??
      discard.error ??
      conversationQuery.error ??
      assistanceStatusQuery.error,
    send,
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

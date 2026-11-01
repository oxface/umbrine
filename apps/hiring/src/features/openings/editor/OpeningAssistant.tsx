import { AssistantPanel } from '@umbrine/assistant';
import type { OpeningEditor } from './useOpeningEditor';
import { useOpeningConversation } from './useOpeningConversation';
import { OpeningProposal } from './OpeningProposal';
export function OpeningAssistant({
  organizationSlug,
  editor,
}: {
  organizationSlug: string;
  editor: OpeningEditor;
}) {
  const assistant = useOpeningConversation(organizationSlug, editor, editor.editable);
  const conversation = assistant.conversation;
  return (
    <AssistantPanel
      messages={(conversation?.messages ?? []).map((message) => ({
        ...message,
        content: message.proposal ? (
          <OpeningProposal
            organizationSlug={organizationSlug}
            proposal={message.proposal}
            source={message.source ?? editor.record.source}
          />
        ) : undefined,
      }))}
      pending={assistant.pending}
      error={assistant.error}
      available={assistant.available && editor.editable}
      reviewing={conversation?.status === 'review'}
      stale={!!assistant.stale || !!conversation?.isStale}
      blocked={editor.dirty || editor.pending || !!editor.save.error || !editor.editable}
      proposal={
        conversation?.status === 'review' && conversation.proposal ? (
          <OpeningProposal
            organizationSlug={organizationSlug}
            proposal={conversation.proposal}
            source={conversation.proposalSource ?? editor.record.source}
          />
        ) : undefined
      }
      scope="whole"
      scopes={[]}
      onScopeChange={() => {}}
      onSend={assistant.send}
      onApply={assistant.apply}
      onDiscard={assistant.discard}
      onStartFresh={assistant.startFresh}
    />
  );
}

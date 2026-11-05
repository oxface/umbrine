import { AssistantPanel } from '@umbrine/assistant';
import { CandidateBriefPreview } from './CandidateBriefPreview';
import { useCandidateBriefConversation } from './useCandidateBriefConversation';
import type { CandidateBriefEditor } from './useCandidateBriefEditor';
export function CandidateBriefAssistant({
  organizationSlug,
  editor,
}: {
  organizationSlug: string;
  editor: CandidateBriefEditor;
}) {
  const assistant = useCandidateBriefConversation(organizationSlug, editor, true);
  const conversation = assistant.conversation;
  return (
    <AssistantPanel
      allowEmptyInitialInstruction
      messages={(conversation?.messages ?? []).map((message) => ({
        ...message,
        content: message.proposal ? (
          <CandidateBriefPreview
            content={message.proposal}
            opening={editor.record.opening}
            context={editor.record.context}
          />
        ) : undefined,
      }))}
      pending={assistant.pending}
      error={assistant.error}
      available={assistant.available && editor.editable}
      reviewing={conversation?.status === 'review'}
      stale={assistant.stale}
      blocked={editor.dirty || editor.pending || !!editor.save.error || !editor.editable}
      proposal={
        conversation?.status === 'review' &&
        conversation.proposal && (
          <CandidateBriefPreview
            content={conversation.proposal}
            opening={editor.record.opening}
            context={editor.record.context}
          />
        )
      }
      onSend={assistant.send}
      onApply={assistant.apply}
      onDiscard={assistant.discard}
      onStartFresh={assistant.startFresh}
    />
  );
}

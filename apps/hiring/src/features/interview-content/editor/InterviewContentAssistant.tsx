import { AssistantPanel } from '@umbrine/assistant';
import { InterviewContentPreview } from '../InterviewContentPreview';
import { useInterviewContentConversation } from './useInterviewContentConversation';
import type { InterviewContentEditor } from './useInterviewContentEditor';
export function InterviewContentAssistant({
  organizationSlug,
  editor,
}: {
  organizationSlug: string;
  editor: InterviewContentEditor;
}) {
  const assistant = useInterviewContentConversation(organizationSlug, editor, true);
  const conversation = assistant.conversation;
  return (
    <AssistantPanel
      allowEmptyInitialInstruction
      messages={(conversation?.messages ?? []).map((message) => ({
        ...message,
        content: message.proposal ? (
          <InterviewContentPreview
            organizationSlug={organizationSlug}
            content={message.proposal.text}
            criteria={message.proposal.criteria}
          />
        ) : undefined,
      }))}
      pending={assistant.pending}
      error={assistant.error}
      available={assistant.available && editor.editable}
      reviewing={conversation?.status === 'review'}
      stale={assistant.stale}
      blocked={
        editor.dirty ||
        editor.pending ||
        !!editor.save.error ||
        !editor.editable ||
        editor.content.criteria.length === 0
      }
      proposal={
        conversation?.status === 'review' &&
        conversation.proposal && (
          <InterviewContentPreview
            organizationSlug={organizationSlug}
            content={conversation.proposal.text}
            criteria={conversation.proposal.criteria}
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

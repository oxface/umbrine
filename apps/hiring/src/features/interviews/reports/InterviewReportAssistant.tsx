import { AssistantPanel } from '@umbrine/assistant';
import { InterviewReportPreview } from './InterviewReportPreview';
import { useInterviewReportConversation } from './useInterviewReportConversation';
import type { InterviewReportEditor } from './useInterviewReportEditor';

export function InterviewReportAssistant({
  organizationSlug,
  editor,
}: {
  organizationSlug: string;
  editor: InterviewReportEditor;
}) {
  const assistant = useInterviewReportConversation(organizationSlug, editor, true);
  const conversation = assistant.conversation;
  return (
    <AssistantPanel
      allowEmptyInitialInstruction
      messages={(conversation?.messages ?? []).map((message) => ({
        ...message,
        content: message.proposal ? (
          <InterviewReportPreview
            content={message.proposal}
            criteria={editor.record.interview.criteria}
          />
        ) : undefined,
      }))}
      pending={assistant.pending}
      error={assistant.error}
      available={assistant.available}
      reviewing={conversation?.status === 'review'}
      stale={assistant.stale}
      blocked={editor.dirty || editor.pending || !!editor.save.error || !editor.editable}
      proposal={
        conversation?.status === 'review' &&
        conversation.proposal && (
          <InterviewReportPreview
            content={conversation.proposal}
            criteria={editor.record.interview.criteria}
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

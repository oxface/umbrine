import { AssistantPanel } from '@umbrine/assistant';
import { OpeningBlueprintPreview } from './OpeningBlueprintPreview';
import { useOpeningBlueprintConversation } from './useOpeningBlueprintConversation';
import type { OpeningBlueprintEditor } from './useOpeningBlueprintEditor';
export function OpeningBlueprintAssistant({
  organizationSlug,
  editor,
}: {
  organizationSlug: string;
  editor: OpeningBlueprintEditor;
}) {
  const assistant = useOpeningBlueprintConversation(organizationSlug, editor, true);
  const conversation = assistant.conversation;
  return (
    <AssistantPanel
      allowEmptyInitialInstruction
      messages={(conversation?.messages ?? []).map((message) => ({
        ...message,
        content: message.proposal ? (
          <OpeningBlueprintPreview content={message.proposal} opening={editor.record.opening} />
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
          <OpeningBlueprintPreview
            content={conversation.proposal}
            opening={editor.record.opening}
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

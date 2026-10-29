import { useTranslation } from '@umbrine/i18n';
import { AssistantPanel } from '@umbrine/assistant';
import { CriterionPreview } from './CriterionPreview';
import { useCriterionConversation } from '../hooks/useCriterionConversation';
import type { CriterionEditor } from '../hooks/useCriterionEditor';

export function CriterionAssistant({
  organizationSlug,
  editor,
}: {
  organizationSlug: string;
  editor: CriterionEditor;
}) {
  const { t } = useTranslation('hiring');
  const assistant = useCriterionConversation(organizationSlug, editor, true);
  const conversation = assistant.conversation;
  return (
    <AssistantPanel
      messages={(conversation?.messages ?? []).map((message) => ({
        ...message,
        content: message.proposal ? <CriterionPreview content={message.proposal} /> : undefined,
      }))}
      pending={assistant.pending}
      error={assistant.error}
      available={assistant.available && editor.editable}
      reviewing={conversation?.status === 'review'}
      stale={assistant.stale}
      blocked={editor.dirty || editor.pending || !!editor.save.error || !editor.editable}
      proposal={
        conversation?.status === 'review' &&
        conversation.proposal && <CriterionPreview content={conversation.proposal} />
      }
      scope={String(assistant.scope)}
      scopes={[
        { value: '1', label: t(($) => $['whole']) },
        { value: '2', label: t(($) => $['descriptionOnly']) },
        { value: '3', label: t(($) => $['rubricOnly']) },
      ]}
      onScopeChange={(value) => assistant.setScope(Number(value))}
      onSend={assistant.send}
      onApply={assistant.apply}
      onDiscard={assistant.discard}
      onStartFresh={assistant.startFresh}
    />
  );
}

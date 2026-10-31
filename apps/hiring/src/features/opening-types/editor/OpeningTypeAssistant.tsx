import { useTranslation } from '@umbrine/i18n';
import { AssistantPanel } from '@umbrine/assistant';
import type { OpeningTypeEditor } from './useOpeningTypeEditor';
import { useOpeningTypeConversation } from './useOpeningTypeConversation';
import { OpeningTypeProposal } from './OpeningTypeProposal';

export function OpeningTypeAssistant({
  organizationSlug,
  editor,
  canMaintainCriteria,
}: {
  organizationSlug: string;
  editor: OpeningTypeEditor;
  canMaintainCriteria: boolean;
}) {
  const { t } = useTranslation('hiring');
  const assistant = useOpeningTypeConversation(organizationSlug, editor, true);
  const conversation = assistant.conversation;
  const requiresMaintenance =
    !canMaintainCriteria && conversation?.proposal?.criteria.some((x) => x.action !== 'Reuse');
  return (
    <AssistantPanel
      messages={(conversation?.messages ?? []).map((message) => ({
        ...message,
        content: message.proposal ? (
          <OpeningTypeProposal proposal={message.proposal} organizationSlug={organizationSlug} />
        ) : undefined,
      }))}
      pending={assistant.pending}
      error={assistant.error}
      available={assistant.available && editor.editable}
      applyBlocked={requiresMaintenance}
      reviewing={conversation?.status === 'review'}
      stale={assistant.stale}
      blocked={editor.dirty || editor.pending || !!editor.save.error || !editor.editable}
      proposal={
        conversation?.status === 'review' &&
        conversation.proposal && (
          <>
            <OpeningTypeProposal
              proposal={conversation.proposal}
              changes={conversation.changes}
              organizationSlug={organizationSlug}
            />
            {requiresMaintenance && (
              <p role="status" className="text-sm text-muted-foreground">
                {t(($) => $['types.criterionMaintainRequired'])}
              </p>
            )}
          </>
        )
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

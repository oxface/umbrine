import { AssistantPanel } from '@umbrine/assistant';
import { useTranslation } from '@umbrine/i18n';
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
  const { t } = useTranslation('hiring');
  const assistant = useInterviewReportConversation(organizationSlug, editor, true);
  const conversation = assistant.conversation;
  const reviewing = conversation?.status === 'review';
  const scopes = [
    { value: 'General', label: t(($) => $['report.refineScope.general']) },
    { value: 'SummaryLayout', label: t(($) => $['report.refineScope.summaryLayout']) },
    { value: 'FindingsLayout', label: t(($) => $['report.refineScope.findingsLayout']) },
    { value: 'ReportLayout', label: t(($) => $['report.refineScope.reportLayout']) },
  ] as const;
  const availableScopes = reviewing
    ? [...scopes]
    : scopes.filter(({ value }) => value === 'General' || value === assistant.scope);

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
      reviewing={reviewing}
      stale={assistant.stale}
      blocked={editor.dirty || editor.pending || !!editor.save.error || !editor.editable}
      sendBlockedReason={
        assistant.layoutSendBlocked
          ? t(($) => $['report.refineScope.layoutUnavailable'])
          : undefined
      }
      proposal={
        conversation?.status === 'review' &&
        conversation.proposal && (
          <InterviewReportPreview
            content={conversation.proposal}
            criteria={editor.record.interview.criteria}
          />
        )
      }
      scope={assistant.scope}
      scopes={availableScopes}
      onScopeChange={(value) => {
        const selection = scopes.find((option) => option.value === value);
        if (selection) assistant.setScope(selection.value);
      }}
      onSend={assistant.send}
      onApply={assistant.apply}
      onDiscard={assistant.discard}
      onStartFresh={assistant.startFresh}
    />
  );
}

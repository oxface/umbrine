import { useEffect, useState } from 'react';
import { AssistantPanel } from '@umbrine/assistant';
import { useTranslation } from '@umbrine/i18n';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { PreparationProposalPreview } from './PreparationProposalPreview';
import { PreparationFeasibility } from './PreparationFeasibility';
import { useInterviewPreparationConversation } from './useInterviewPreparationConversation';
import type { InterviewPreparationEditor } from './useInterviewPreparationEditor';

export function InterviewPreparationAssistant({
  organizationSlug,
  editor,
  onPendingChange,
}: {
  organizationSlug: string;
  editor: InterviewPreparationEditor;
  onPendingChange: (pending: boolean) => void;
}) {
  const { t } = useTranslation('hiring');
  const [selected, setSelected] = useState<string[] | null>(null);
  const assistant = useInterviewPreparationConversation(organizationSlug, editor, true, selected);
  const participantIds = assistant.participantIds;
  useEffect(() => {
    onPendingChange(assistant.pending);
  }, [assistant.pending, onPendingChange]);
  const conversation = assistant.conversation;
  const attendeesChanged =
    conversation?.status === 'review' &&
    JSON.stringify([...participantIds].sort()) !==
      JSON.stringify([...(conversation.participantIds ?? [])].sort());
  return (
    <div className="grid min-w-0 gap-4">
      <fieldset
        className="grid gap-3 rounded-xl border border-border bg-card p-5"
        disabled={assistant.pending}
      >
        <legend className="px-1 text-sm font-medium">
          {t(($) => $['interviewPreparation.attendees'])}
        </legend>
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['interviewPreparation.attendeesHelp'])}
        </p>
        {editor.record.pool.members
          .filter((person) => person.isActive)
          .map((person) => (
            <label key={person.personId} className="flex items-start gap-3 text-sm">
              <Checkbox
                checked={participantIds.includes(person.personId)}
                onCheckedChange={(checked) =>
                  setSelected(
                    checked
                      ? [...participantIds, person.personId]
                      : participantIds.filter((id) => id !== person.personId),
                  )
                }
              />
              <span>
                {person.displayName}
                <span className="block text-xs text-muted-foreground">
                  {person.expertise.technologies.join(', ')}
                </span>
              </span>
            </label>
          ))}
      </fieldset>
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $['interviewPreparation.assistantHelp'])}
      </p>
      {attendeesChanged && (
        <p role="status" className="m-0 text-sm text-muted-foreground">
          {t(($) => $['interviewPreparation.attendeesChanged'])}
        </p>
      )}
      <AssistantPanel
        allowEmptyInitialInstruction
        messages={(conversation?.messages ?? []).map((message) => ({
          ...message,
          content: message.proposal ? (
            <PreparationProposalPreview
              proposal={message.proposal}
              record={editor.record}
              materials={conversation?.materials}
              organizationSlug={organizationSlug}
            />
          ) : undefined,
        }))}
        pending={assistant.pending}
        error={assistant.error}
        available={assistant.available}
        reviewing={conversation?.status === 'review'}
        stale={assistant.stale}
        applyBlocked={attendeesChanged}
        blocked={editor.dirty || editor.pending || !!editor.save.error}
        proposal={
          conversation?.status === 'review' &&
          conversation.proposal && (
            <div className="grid gap-5">
              <PreparationProposalPreview
                proposal={conversation.proposal}
                record={editor.record}
                materials={conversation?.materials}
                organizationSlug={organizationSlug}
              />
              <PreparationFeasibility
                organizationSlug={organizationSlug}
                record={editor.record}
                pending={false}
                analysis={conversation.analysis}
              />
            </div>
          )
        }
        onSend={assistant.send}
        onApply={assistant.apply}
        onDiscard={assistant.discard}
        onStartFresh={assistant.startFresh}
      />
    </div>
  );
}

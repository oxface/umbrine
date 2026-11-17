import { useState } from 'react';
import { ContextHelp } from '@umbrine/app-shell/help';
import { CheckIcon, SparklesIcon } from 'lucide-react';
import { AssistantPanel } from '@umbrine/assistant';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { PlanningProposal } from './PlanningProposal';
import { usePlanningAssistant } from './usePlanningAssistant';

type Props = Parameters<typeof usePlanningAssistant>[0] & { disabled: boolean };
export function PlanningAssistant(props: Props) {
  const { t } = useTranslation('growth');
  const [open, setOpen] = useState(false);
  const label = t(($) =>
    props.target.kind === 'Baseline'
      ? $.planning.baselineAssistant
      : props.target.kind === 'Objectives'
        ? $.planning.planGaps
        : $.planning.skillAssistant,
  );
  return (
    <div className="min-w-0">
      <Button
        variant="outline"
        disabled={
          props.disabled ||
          (props.target.kind === 'Objectives' && !props.selectedRequirements.length)
        }
        onClick={() => setOpen(true)}
      >
        <SparklesIcon aria-hidden="true" />
        {label}
      </Button>
      {open && <PlanningSession {...props} label={label} onClose={() => setOpen(false)} />}
    </div>
  );
}
function PlanningSession(props: Props & { label: string; onClose: () => void }) {
  const { t } = useTranslation('growth');
  const session = usePlanningAssistant(props);
  const { conversation, assistanceStatusQuery, conversationQuery, send, apply, discard } = session;
  const pending = send.isPending || apply.isPending || discard.isPending;
  useUnsavedChanges(pending);
  return (
    <RecordPanel
      title={props.label}
      description={t(($) => $.planning.draftHelp)}
      onClose={props.onClose}
      busy={pending}
    >
      <div className="space-y-4">
        <div className="flex justify-end">
          <ContextHelp
            label={props.label}
            article="growth/assistance"
            section={props.target.kind === 'Skill' ? 'skills' : 'planning'}
          />
        </div>
        {apply.isSuccess && (
          <p role="status" className="flex items-center gap-2 text-sm">
            <CheckIcon className="size-4" aria-hidden="true" />
            {t(($) => $.planning.applied)}
          </p>
        )}
        <ErrorMessage error={assistanceStatusQuery.error ?? conversationQuery.error} />
        {props.target.kind === 'Objectives' && (
          <p className="text-sm">
            {t(($) => $.planning.selectedSkills, { count: props.selectedRequirements.length })}
          </p>
        )}
        {session.selectionChanged && (
          <p role="status" className="text-sm">
            {t(($) => $.planning.selectionChanged)}
          </p>
        )}
        <AssistantPanel
          available={assistanceStatusQuery.data?.isConfigured ?? false}
          messages={(conversation?.messages ?? []).map((message) => ({
            ...message,
            content: message.proposal ? (
              <PlanningProposal
                proposal={message.proposal}
                organizationSlug={props.organizationSlug}
              />
            ) : undefined,
          }))}
          proposal={
            conversation?.proposal ? (
              <PlanningProposal
                proposal={conversation.proposal}
                organizationSlug={props.organizationSlug}
                selected={session.selectedItems}
                onSelect={conversation.status === 'review' ? session.setSelectedItems : undefined}
              />
            ) : undefined
          }
          pending={pending}
          error={send.error ?? apply.error ?? discard.error}
          reviewing={conversation?.status === 'review'}
          stale={conversation?.isStale ?? false}
          blocked={
            props.disabled ||
            session.accessRefused ||
            conversationQuery.isFetching ||
            assistanceStatusQuery.isFetching ||
            (props.target.kind === 'Objectives' && !props.selectedRequirements.length)
          }
          applyBlocked={
            session.selectionChanged ||
            (props.target.kind !== 'Skill' && !session.selectedItems.length)
          }
          onSend={(instruction) => send.mutateAsync(instruction)}
          onApply={() => apply.mutate()}
          onDiscard={() => discard.mutate()}
          onStartFresh={session.startFresh}
        />
      </div>
    </RecordPanel>
  );
}

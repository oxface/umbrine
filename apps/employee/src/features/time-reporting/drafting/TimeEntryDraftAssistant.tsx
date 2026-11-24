import { AssistantPanel, type AssistantMessage } from '@umbrine/assistant';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { formatWorkDate } from '@umbrine/time-reporting-work';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { DraftPreview } from './api';
import { useTimeEntryDraftAssistant } from './useTimeEntryDraftAssistant';

export function TimeEntryDraftAssistant({
  organizationSlug,
  month,
  onClose,
  onApplied,
}: {
  organizationSlug: string;
  month: string;
  onClose: () => void;
  onApplied: () => void;
}) {
  const { t } = useTranslation('timeReporting');
  const assistant = useTimeEntryDraftAssistant({ organizationSlug, month }, onApplied);
  const { query, conversation, selected, send, apply, discard } = assistant;
  const pending = send.isPending || apply.isPending || discard.isPending;
  useUnsavedChanges(pending);
  const messages: AssistantMessage[] = (conversation?.turns ?? []).flatMap((turn, index) => [
    { id: `instruction-${index}`, role: 'user', text: turn.instruction, at: turn.at },
    ...(turn.proposal
      ? [
          {
            id: `proposal-${index}`,
            role: 'assistant',
            text: 'proposal',
            at: turn.at,
            content: <EntrySuggestions proposal={turn.proposal} />,
          },
        ]
      : []),
  ]);
  const proposal = conversation?.proposal;

  return (
    <RecordPanel
      title={t(($) => $.draftTimeWithAi)}
      description={t(($) => $.assistantDraftInstructions)}
      onClose={onClose}
      busy={pending}
    >
      {query.isFetching && !query.isFetchedAfterMount ? (
        <p role="status" className="m-0 text-sm">
          {t(($) => $.assistantProposalLoading)}
        </p>
      ) : (
        <div className="grid gap-3">
          <ErrorMessage error={query.error} />
          <AssistantPanel
            available={assistant.available}
            messages={messages}
            proposal={
              proposal && (
                <EntrySuggestions
                  key={conversation?.version}
                  proposal={proposal}
                  selected={selected}
                  onToggle={assistant.toggle}
                  disabled={pending}
                />
              )
            }
            pending={pending}
            error={send.error ?? apply.error ?? discard.error}
            reviewing={Boolean(proposal)}
            stale={conversation?.isStale ?? false}
            blocked={assistant.blocked}
            applyBlocked={!selected.length}
            onSend={(instruction) => send.mutateAsync(instruction)}
            onApply={() => conversation && apply.mutate(conversation.version)}
            onDiscard={() => conversation && discard.mutate(conversation.version)}
            onStartFresh={assistant.startFresh}
          />
        </div>
      )}
    </RecordPanel>
  );
}

function EntrySuggestions({
  proposal,
  selected = [],
  onToggle,
  disabled,
}: {
  proposal: DraftPreview;
  selected?: number[];
  onToggle?: (index: number, checked: boolean) => void;
  disabled?: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  return (
    <div className="grid gap-3">
      {proposal.entries.length > 0 && (
        <fieldset className="grid gap-2">
          <legend className="mb-1 text-sm font-semibold">
            {t(($) => $.assistantProposedEntries)}
          </legend>
          {proposal.entries.map((entry, index) => {
            const hours = t(($) => $.hoursAmount, {
              hours: formatNumber(Number(entry.hours), locale),
            });
            return (
              <label
                key={index}
                className="flex min-w-0 items-start gap-3 rounded-md border border-border p-2.5 text-sm"
              >
                {onToggle && (
                  <Checkbox
                    className="mt-0.5"
                    checked={selected.includes(index)}
                    disabled={disabled}
                    onCheckedChange={(checked) => onToggle(index, checked)}
                  />
                )}
                <span className="grid min-w-0 flex-1 gap-0.5">
                  <span className="font-medium wrap-break-word">
                    {entry.project} / {entry.article}
                  </span>
                  <span className="text-xs text-muted-foreground">
                    {formatWorkDate(locale, entry.workDate)}
                  </span>
                  {entry.isProvisional && (
                    <span className="text-xs text-muted-foreground">{t(($) => $.provisional)}</span>
                  )}
                </span>
                <span className="shrink-0 tabular-nums">{hours}</span>
              </label>
            );
          })}
        </fieldset>
      )}
      {proposal.questions.length > 0 && (
        <div>
          <p className="m-0 text-sm font-semibold">{t(($) => $.assistantDraftQuestions)}</p>
          <ul className="m-0 list-disc space-y-1 pl-5 text-sm text-muted-foreground">
            {proposal.questions.map((question, index) => (
              <li key={index}>{question}</li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}

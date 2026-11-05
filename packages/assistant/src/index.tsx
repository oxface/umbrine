import { useId, useState, type ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { SparklesIcon, SendIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { Textarea } from '@umbrine/ui/components/textarea';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';

import { AssistantTimeline, type AssistantMessage } from './AssistantTimeline';
export type { AssistantMessage } from './AssistantTimeline';
export { AssistantWorkspace } from './AssistantWorkspace';
export { FormattableMarkdownField } from './formatting/FormattableMarkdownField';
export type { FormatText, TextFormattingInput } from './formatting/useTextFormatting';
export type AssistantScope = { value: string; label: string };

// Presentation only: the feature owns queries, provider execution, proposal shape and adoption.
export function AssistantPanel({
  messages,
  proposal,
  pending,
  error,
  available,
  reviewing,
  stale,
  blocked,
  applyBlocked = false,
  allowEmptyInitialInstruction = false,
  scope,
  scopes = [],
  onScopeChange,
  onSend,
  onApply,
  onDiscard,
  onStartFresh,
}: {
  messages: readonly AssistantMessage[];
  proposal?: ReactNode;
  pending: boolean;
  error: Error | null;
  available: boolean;
  reviewing: boolean;
  stale: boolean;
  blocked: boolean;
  applyBlocked?: boolean;
  allowEmptyInitialInstruction?: boolean;
  scope?: string;
  scopes?: AssistantScope[];
  onScopeChange?: (value: string) => void;
  onSend: (instruction: string) => Promise<unknown>;
  onApply: () => void;
  onDiscard: () => void;
  onStartFresh: () => void;
}) {
  const { t } = useTranslation('assistant');
  const inputId = useId();
  const [instruction, setInstruction] = useState('');
  useUnsavedChanges(instruction.trim().length > 0);
  const instructionRequired = reviewing || !allowEmptyInitialInstruction;
  // The active proposal has its own review area; earlier proposals stay in history.
  const activeProposalMessageId = proposal
    ? messages.filter((message) => message.role === 'assistant' && message.content).at(-1)?.id
    : undefined;
  const timelineMessages = activeProposalMessageId
    ? messages.filter((message) => message.id !== activeProposalMessageId)
    : messages;

  return (
    <Card role="region" aria-label={t(($) => $['title'])} className="min-w-0">
      <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-3">
        <div className="space-y-1">
          <h2 className="m-0 flex items-center gap-2 text-base font-semibold">
            <SparklesIcon className="size-4" aria-hidden="true" />
            {t(($) => $['title'])}
          </h2>
          <p className="m-0 text-xs text-muted-foreground">{t(($) => $['private'])}</p>
        </div>
        {messages.length > 0 && (
          <Button variant="ghost" size="sm" disabled={pending} onClick={onStartFresh}>
            {t(($) => $['fresh'])}
          </Button>
        )}
      </CardHeader>
      <CardContent className="grid gap-5">
        {!available && (
          <p className="text-sm text-muted-foreground">{t(($) => $['unavailable'])}</p>
        )}
        <AssistantTimeline messages={timelineMessages} pending={pending} failed={!!error} />
        <ErrorMessage error={error} />
        {stale && (
          <p role="status" className="rounded-md bg-muted p-3 text-sm">
            {t(($) => $['stale'])}
          </p>
        )}
        {proposal && (
          <div
            className="space-y-3 rounded-lg border border-border p-4"
            aria-label={t(($) => $['proposal'])}
          >
            {proposal}
          </div>
        )}
        {reviewing && (
          <div className="flex flex-wrap gap-2">
            <Button disabled={pending || blocked || applyBlocked || stale} onClick={onApply}>
              {t(($) => $['apply'])}
            </Button>
            <Button variant="outline" disabled={pending} onClick={onDiscard}>
              {t(($) => $['discard'])}
            </Button>
          </div>
        )}
        <form
          className="grid gap-4"
          onSubmit={(event) => {
            event.preventDefault();
            if ((instructionRequired && !instruction.trim()) || pending || blocked || !available)
              return;
            const submitted = instruction;
            void onSend(submitted)
              .then(() => setInstruction((current) => (current === submitted ? '' : current)))
              .catch(() => {});
          }}
        >
          {scopes.length > 1 && onScopeChange && (
            <FieldSelect
              label={t(($) => $['scope'])}
              value={scope ?? ''}
              options={scopes}
              onChange={onScopeChange}
              disabled={pending || !available}
            />
          )}
          <label htmlFor={inputId} className="block text-sm font-medium">
            {t(($) => $[instructionRequired ? 'instruction' : 'instructionOptional'])}
          </label>
          <Textarea
            id={inputId}
            value={instruction}
            className="min-h-[calc(4lh+1rem)] max-h-[calc(10lh+1rem)] resize-none overflow-y-auto"
            rows={4}
            onChange={(event) => setInstruction(event.target.value)}
            disabled={pending || !available}
            placeholder={t(($) => $['placeholder'])}
          />
          <p className="m-0 text-xs text-muted-foreground">{t(($) => $['contextUnchanged'])}</p>
          <Button
            type="submit"
            disabled={
              pending || blocked || !available || (instructionRequired && !instruction.trim())
            }
          >
            <SendIcon aria-hidden="true" className="size-4" />
            {pending
              ? t(($) => $['working'])
              : reviewing
                ? t(($) => $['refine'])
                : t(($) => $['generate'])}
          </Button>
          {blocked && (
            <p className="m-0 text-xs text-muted-foreground">{t(($) => $['saveFirst'])}</p>
          )}
        </form>
      </CardContent>
    </Card>
  );
}

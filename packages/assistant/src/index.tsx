import { useId, useState, type ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { SparklesIcon, SendIcon, PlusIcon, CheckIcon, XIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import {
  InputGroup,
  InputGroupTextarea,
  InputGroupAddon,
} from '@umbrine/ui/components/input-group';
import { Alert, AlertDescription } from '@umbrine/ui/components/alert';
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
  sendBlockedReason,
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
  sendBlockedReason?: string;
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
  const sendDisabled =
    pending ||
    blocked ||
    !!sendBlockedReason ||
    !available ||
    (instructionRequired && !instruction.trim());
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
          <Button variant="outline" size="sm" disabled={pending} onClick={onStartFresh}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $['fresh'])}
          </Button>
        )}
      </CardHeader>
      <CardContent className="grid gap-5">
        {!available && (
          <Alert role="status">
            <AlertDescription>{t(($) => $['unavailable'])}</AlertDescription>
          </Alert>
        )}
        <AssistantTimeline messages={timelineMessages} pending={pending} failed={!!error} />
        <ErrorMessage error={error} />
        {stale && (
          <Alert role="status">
            <AlertDescription>{t(($) => $['stale'])}</AlertDescription>
          </Alert>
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
              <CheckIcon aria-hidden="true" />
              {t(($) => $['apply'])}
            </Button>
            <Button variant="outline" disabled={pending} onClick={onDiscard}>
              <XIcon aria-hidden="true" />
              {t(($) => $['discard'])}
            </Button>
          </div>
        )}
        <form
          className="grid gap-4"
          onSubmit={(event) => {
            event.preventDefault();
            if (sendDisabled) return;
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
          <InputGroup className="h-auto items-stretch">
            <InputGroupTextarea
              id={inputId}
              value={instruction}
              className="min-h-[calc(4lh+1rem)] max-h-[calc(10lh+1rem)] resize-none overflow-y-auto"
              rows={4}
              onChange={(event) => setInstruction(event.target.value)}
              disabled={pending || !available}
              placeholder={t(($) => $['placeholder'])}
            />
            <InputGroupAddon align="block-end" className="justify-end">
              <Button type="submit" disabled={sendDisabled}>
                <SendIcon aria-hidden="true" className="size-4" />
                {pending
                  ? t(($) => $['working'])
                  : reviewing
                    ? t(($) => $['refine'])
                    : t(($) => $['generate'])}
              </Button>
            </InputGroupAddon>
          </InputGroup>
          <p className="m-0 text-xs text-muted-foreground">{t(($) => $['contextUnchanged'])}</p>

          {sendBlockedReason && (
            <p role="status" className="m-0 text-xs text-muted-foreground">
              {sendBlockedReason}
            </p>
          )}
          {blocked && (
            <p className="m-0 text-xs text-muted-foreground">{t(($) => $['saveFirst'])}</p>
          )}
        </form>
      </CardContent>
    </Card>
  );
}

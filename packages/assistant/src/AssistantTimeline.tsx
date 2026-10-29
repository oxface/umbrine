import type { ReactNode } from 'react';
import { ChevronDownIcon, CircleCheckIcon, LoaderCircleIcon } from 'lucide-react';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from '@umbrine/ui/components/collapsible';

export type AssistantMessage = {
  id: string;
  role: string;
  text: string;
  at: string;
  content?: ReactNode;
};

export function AssistantTimeline({
  messages,
  pending,
  failed,
}: {
  messages: readonly AssistantMessage[];
  pending: boolean;
  failed: boolean;
}) {
  const { t } = useTranslation('assistant');
  const activities: Record<string, string> = {
    preparing: t(($) => $['activity.preparing']),
    drafting: t(($) => $['activity.drafting']),
    review: t(($) => $['activity.review']),
    applied: t(($) => $['activity.applied']),
    discarded: t(($) => $['activity.discarded']),
    failed: t(($) => $['activity.failed']),
  };

  return (
    <div className="space-y-3">
      {messages.length > 0 && (
        <ol
          className="m-0 max-h-96 list-none space-y-3 overflow-y-auto p-0"
          aria-label={t(($) => $['conversation'])}
        >
          {messages.map((message) => (
            <li
              key={message.id}
              className={
                message.role === 'activity'
                  ? 'flex flex-wrap items-center gap-x-2 gap-y-1 px-1 text-xs text-muted-foreground'
                  : message.role === 'user'
                    ? 'ml-4 rounded-lg bg-muted p-3'
                    : 'mr-4 rounded-lg border border-border p-3'
              }
            >
              {message.role === 'activity' ? (
                <>
                  <CircleCheckIcon className="size-3 shrink-0" aria-hidden="true" />
                  <span>{activities[message.text] ?? t(($) => $['activity.updated'])}</span>
                </>
              ) : (
                <>
                  <p className="mb-1 text-xs font-medium">
                    {message.role === 'user' ? t(($) => $['you']) : t(($) => $['assistant'])}
                  </p>
                  <p className="m-0 whitespace-pre-wrap wrap-break-word text-sm">
                    {message.role === 'assistant' && message.text === 'proposal'
                      ? t(($) => $['proposalReady'])
                      : message.text}
                  </p>
                  {message.content && (
                    <Collapsible className="mt-3">
                      <CollapsibleTrigger render={<Button variant="outline" size="sm" />}>
                        {t(($) => $['viewProposal'])}
                        <ChevronDownIcon className="size-4" aria-hidden="true" />
                      </CollapsibleTrigger>
                      <CollapsibleContent className="mt-3 space-y-3 border-t border-border pt-3">
                        {message.content}
                      </CollapsibleContent>
                    </Collapsible>
                  )}
                </>
              )}
              <time
                className={
                  message.role === 'activity'
                    ? 'ml-auto'
                    : 'mt-2 block text-xs text-muted-foreground'
                }
                dateTime={message.at}
              >
                {formatDateTime(message.at)}
              </time>
            </li>
          ))}
        </ol>
      )}
      {pending && (
        <p role="status" className="m-0 flex items-center gap-2 rounded-lg bg-muted p-3 text-sm">
          <LoaderCircleIcon className="size-4 animate-spin" aria-hidden="true" />
          {t(($) => $['working'])}
        </p>
      )}
      {failed && (
        <p role="status" className="m-0 text-sm text-destructive">
          {t(($) => $['activity.failed'])}
        </p>
      )}
    </div>
  );
}

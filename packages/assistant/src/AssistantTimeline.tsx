import { CircleCheckIcon, CircleDotIcon, TriangleAlertIcon } from 'lucide-react';
import type { ReactNode } from 'react';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import {
  Message,
  MessageContent,
  MessageHeader,
  MessageFooter,
} from '@umbrine/ui/components/message';
import { Bubble } from '@umbrine/ui/components/bubble';
import { Marker } from '@umbrine/ui/components/marker';
import { Trace } from '@umbrine/ui/components/trace';
import { Spinner } from '@umbrine/ui/components/spinner';
import { Alert, AlertDescription } from '@umbrine/ui/components/alert';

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
          className="m-0 max-h-96 list-none space-y-4 overflow-y-auto p-1"
          aria-label={t(($) => $['conversation'])}
        >
          {messages.map((message) => {
            const time = <time dateTime={message.at}>{formatDateTime(message.at)}</time>;
            const Icon =
              message.text === 'failed'
                ? TriangleAlertIcon
                : message.text === 'applied'
                  ? CircleCheckIcon
                  : CircleDotIcon;
            return (
              <li key={message.id}>
                {message.role === 'activity' ? (
                  <Marker>
                    <Icon className="size-3.5 shrink-0" aria-hidden="true" />
                    <span>{activities[message.text] ?? t(($) => $['activity.updated'])}</span>
                    <span className="ml-auto">{time}</span>
                  </Marker>
                ) : (
                  <Message align={message.role === 'user' ? 'end' : 'start'}>
                    <MessageContent>
                      <MessageHeader>
                        {message.role === 'user' ? t(($) => $['you']) : t(($) => $['assistant'])}
                      </MessageHeader>
                      <Bubble variant={message.role === 'user' ? 'default' : 'outline'}>
                        <p className="m-0 whitespace-pre-wrap wrap-break-word text-sm">
                          {message.role === 'assistant' && message.text === 'proposal'
                            ? t(($) => $['proposalReady'])
                            : message.text}
                        </p>
                        {message.content && (
                          <Trace label={t(($) => $['viewProposal'])}>{message.content}</Trace>
                        )}
                      </Bubble>
                      <MessageFooter>{time}</MessageFooter>
                    </MessageContent>
                  </Message>
                )}
              </li>
            );
          })}
        </ol>
      )}
      {pending && (
        <Marker role="status" className="rounded-lg bg-muted p-3">
          <Spinner />
          {t(($) => $['working'])}
        </Marker>
      )}
      {failed && (
        <Alert variant="destructive" role="status">
          <AlertDescription>{t(($) => $['activity.failed'])}</AlertDescription>
        </Alert>
      )}
    </div>
  );
}

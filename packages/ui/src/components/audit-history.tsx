import { useLocale, useTranslation, formatDateTime } from '@umbrine/i18n';
import type { ReactNode } from 'react';
import { HistoryIcon } from 'lucide-react';
import { Card, CardHeader, CardDescription, CardContent } from './card';
import { ErrorMessage } from './error-message';

export type AuditEntry = {
  id: string;
  occurredAt: string;
  actorId: string;
  action: string;
  schemaVersion: number | string;
};
export type AuditEventPresentation = { title: string; details?: ReactNode };

// Aggregate adapters interpret event payloads; shared UI owns timeline, loading and metadata.
export function AuditHistory<T extends AuditEntry>({
  title,
  entries,
  pending,
  error,
  renderEvent,
  actorName,
}: {
  title: string;
  entries?: readonly T[];
  pending: boolean;
  error: Error | null;
  renderEvent: (entry: T) => AuditEventPresentation;
  actorName?: (actorId: string) => string | undefined;
}) {
  const { t } = useTranslation('common');
  const locale = useLocale();

  return (
    <Card role="region" aria-label={title}>
      <CardHeader>
        <h2 className="m-0 text-base font-semibold">{title}</h2>
        <CardDescription>
          {t(($) => $['audit-history.recentChangesWithWhoMadeThemAndWhen'])}
        </CardDescription>
      </CardHeader>
      <CardContent>
        <ErrorMessage error={error} />
        {pending && <p role="status">{t(($) => $['audit-history.loadingHistory'])}</p>}
        {!error &&
          !pending &&
          (entries?.length ? (
            <ol className="m-0 list-none p-0">
              {entries.map((entry) => {
                const event = renderEvent(entry);
                return (
                  <li
                    key={entry.id}
                    className="relative ml-2 border-l border-border pb-6 pl-6 last:border-transparent last:pb-0"
                  >
                    <span
                      aria-hidden="true"
                      className="absolute -left-1.5 top-1 size-3 rounded-full border-2 border-card bg-primary/60"
                    />
                    <div className="space-y-1">
                      <h3 className="m-0 text-sm font-medium">{event.title}</h3>
                      {event.details && (
                        <div className="wrap-break-word text-sm text-muted-foreground">
                          {event.details}
                        </div>
                      )}
                      <div className="flex flex-wrap gap-x-2 gap-y-1 text-xs text-muted-foreground">
                        <span title={entry.actorId}>
                          {actorName?.(entry.actorId) ??
                            t(($) => $['audit-history.account'], { id: entry.actorId.slice(0, 8) })}
                        </span>
                        <span aria-hidden="true">·</span>
                        <time dateTime={entry.occurredAt}>
                          {formatDateTime(entry.occurredAt, undefined, locale)}
                        </time>
                      </div>
                    </div>
                  </li>
                );
              })}
            </ol>
          ) : (
            <div className="flex items-center gap-3 rounded-lg bg-muted/50 p-4 text-muted-foreground">
              <HistoryIcon aria-hidden="true" className="size-4" />
              {t(($) => $['audit-history.noActivityYet'])}
            </div>
          ))}
      </CardContent>
    </Card>
  );
}

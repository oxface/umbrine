import { formatDateTime, formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { formatWorkDate } from './reporting-dates';
import type { TimeEntry } from './api';

type HistoryLabel =
  | 'historySaved'
  | 'historySubmitted'
  | 'historyApproved'
  | 'historyReturned'
  | 'historyConfirmed'
  | 'historyProjectApproval'
  | 'historyClarificationSaved'
  | 'reallocationApplied';

const historyLabels: Partial<Record<number, HistoryLabel>> = {
  1: 'historySaved',
  2: 'historySubmitted',
  3: 'historyApproved',
  4: 'historyReturned',
  5: 'historyConfirmed',
  6: 'historyProjectApproval',
  7: 'historyClarificationSaved',
};

export function TimeEntryHistory({ entry }: { entry: TimeEntry }) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const history = [...entry.history].reverse();

  return (
    <section className="space-y-2 border-t border-border pt-3">
      <h3 className="m-0 text-sm font-semibold">{t(($) => $.history)}</h3>
      <ol className="m-0 list-none divide-y divide-border p-0">
        {history.map((item, index) => (
          <li key={index} className="min-w-0 space-y-0.5 py-2 first:pt-0 last:pb-0">
            <div className="flex flex-wrap items-baseline justify-between gap-1">
              <p className="m-0 text-sm font-medium">
                {t(
                  ($) =>
                    $[
                      entry.reallocation && item.action === 3
                        ? 'reallocationApplied'
                        : (historyLabels[item.action] ?? 'historyChanged')
                    ],
                )}
              </p>
              <time dateTime={item.actedAt} className="text-xs text-muted-foreground">
                {formatDateTime(item.actedAt, undefined, locale)}
              </time>
            </div>
            <p className="m-0 text-sm wrap-break-word text-muted-foreground">
              {t(($) => $.historyFields, {
                project: item.projectName,
                article: item.articleName,
                hours: formatNumber(Number(item.hours), locale),
              })}
            </p>
            <p className="m-0 text-xs text-muted-foreground">
              {t(($) => $.historyWorkDate, { date: formatWorkDate(locale, item.workDate) })}
              {item.isProvisional && <> · {t(($) => $.provisional)}</>}
            </p>
            {item.correctionReason && item.action === 2 && (
              <p className="m-0 text-sm wrap-break-word whitespace-pre-wrap">
                {item.correctionReason}
              </p>
            )}
            {item.returnReason && (
              <p className="m-0 text-sm wrap-break-word whitespace-pre-wrap">{item.returnReason}</p>
            )}
            {item.workNote && item.action === 2 && (
              <div className="space-y-0.5">
                <p className="m-0 text-xs text-muted-foreground">{t(($) => $.workNoteTitle)}</p>
                <p className="m-0 text-sm wrap-break-word whitespace-pre-wrap">{item.workNote}</p>
              </div>
            )}
            {item.clarification && (
              <div className="space-y-0.5">
                <p className="m-0 text-xs text-muted-foreground">{t(($) => $.clarification)}</p>
                <p className="m-0 text-sm wrap-break-word whitespace-pre-wrap">
                  {item.clarification}
                </p>
              </div>
            )}
          </li>
        ))}
      </ol>
    </section>
  );
}

import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { TimeEntryHistory } from './TimeEntryHistory';
import { TimeEntryStatus } from './TimeEntryStatus';
import { formatWorkDate } from './reporting-dates';
import type { TimeEntry } from './api';

export function TimeEntryDetails({
  entry,
  showPerson = false,
}: {
  entry: TimeEntry;
  showPerson?: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();

  return (
    <>
      <dl className="m-0 grid grid-cols-[minmax(5.5rem,max-content)_minmax(0,1fr)] items-baseline gap-x-4 gap-y-1.5 text-sm">
        {showPerson && (
          <>
            <dt className="text-muted-foreground">{t(($) => $.person)}</dt>
            <dd className="m-0 wrap-break-word">{entry.personName}</dd>
          </>
        )}
        <dt className="text-muted-foreground">{t(($) => $.workDate)}</dt>
        <dd className="m-0">
          <time dateTime={entry.workDate}>{formatWorkDate(locale, entry.workDate)}</time>
        </dd>
        <dt className="text-muted-foreground">{t(($) => $.project)}</dt>
        <dd className="m-0 wrap-break-word">{entry.projectName}</dd>
        <dt className="text-muted-foreground">{t(($) => $.article)}</dt>
        <dd className="m-0 wrap-break-word">{entry.articleName}</dd>
        <dt className="text-muted-foreground">{t(($) => $.hours)}</dt>
        <dd className="m-0 tabular-nums">{formatNumber(Number(entry.hours), locale)}</dd>
        <dt className="text-muted-foreground">{t(($) => $.status)}</dt>
        <dd className="m-0">
          <TimeEntryStatus entry={entry} />
        </dd>
      </dl>
      <TimeEntryHistory entry={entry} />
    </>
  );
}

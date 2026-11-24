import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { TimeEntryHistory } from './TimeEntryHistory';
import { TimeEntryStatus } from './TimeEntryStatus';
import { formatReportingMonth, formatWorkDate } from './reporting-dates';
import type { TimeEntry } from './api';

export function TimeEntryDetails({
  entry,
  showPerson = false,
  counterpart,
}: {
  entry: TimeEntry;
  showPerson?: boolean;
  counterpart?: TimeEntry;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const absence = entry.absenceSource;

  return (
    <div className="grid gap-3">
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
        {entry.adjustment && (
          <>
            <dt className="text-muted-foreground">{t(($) => $.month)}</dt>
            <dd className="m-0">{formatReportingMonth(locale, entry.adjustment.reportingMonth)}</dd>
            {entry.adjustment.reason && (
              <>
                <dt className="text-muted-foreground">{t(($) => $.adjustmentReason)}</dt>
                <dd className="m-0 wrap-break-word whitespace-pre-wrap">
                  {entry.adjustment.reason}
                </dd>
              </>
            )}
          </>
        )}
        <dt className="text-muted-foreground">{t(($) => $.project)}</dt>
        <dd className="m-0 wrap-break-word">
          {entry.projectName || t(($) => $.absenceAdjustmentNeedsMapping)}
        </dd>
        <dt className="text-muted-foreground">{t(($) => $.article)}</dt>
        <dd className="m-0 wrap-break-word">{entry.articleName || '—'}</dd>
        <dt className="text-muted-foreground">
          {t(
            ($) =>
              $[
                entry.reallocation || (entry.adjustment && absence)
                  ? 'reallocationChange'
                  : entry.adjustment
                    ? 'adjustmentHours'
                    : 'hours'
              ],
          )}
        </dt>
        <dd className="m-0 tabular-nums">
          {entry.adjustment
            ? new Intl.NumberFormat(locale, { signDisplay: 'exceptZero' }).format(
                Number(entry.hours),
              )
            : formatNumber(Number(entry.hours), locale)}
        </dd>
        {counterpart && (
          <>
            <dt className="text-muted-foreground">
              {t(
                ($) =>
                  $[Number(entry.hours) < 0 ? 'reallocationDestination' : 'reallocationSource'],
              )}
            </dt>
            <dd className="m-0 wrap-break-word">
              {counterpart.projectName} · {counterpart.articleName}
            </dd>
          </>
        )}
        <dt className="text-muted-foreground">{t(($) => $.status)}</dt>
        <dd className="m-0">
          <TimeEntryStatus entry={entry} />
        </dd>
        {absence?.category === 3 && (
          <>
            <dt className="text-muted-foreground">{t(($) => $.absencePayment)}</dt>
            <dd className="m-0">{t(($) => $[absence.isPaid ? 'paid' : 'unpaid'])}</dd>
          </>
        )}
      </dl>
      {absence ? (
        <p className="m-0 border-t border-border pt-3 text-sm text-muted-foreground">
          {t(
            ($) => $[entry.adjustment ? 'absenceAdjustmentFromPersonnel' : 'absenceFromPersonnel'],
          )}
        </p>
      ) : (
        <TimeEntryHistory entry={entry} />
      )}
    </div>
  );
}

import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { TableCell, TableHead, TableRow } from '@umbrine/ui/components/table';
import type { TimeEntry } from './api';
import { entryStatuses } from './TimeEntryStatus';

const shownStatuses = [
  { key: 'draft', status: entryStatuses.draft },
  { key: 'submitted', status: entryStatuses.submitted },
  { key: 'approved', status: entryStatuses.approved },
  { key: 'returnedHours', status: entryStatuses.returned },
  { key: 'absenceHours', status: entryStatuses.sourceAccepted },
  { key: 'leavePending', status: entryStatuses.leavePending },
] as const;

export function useTimeEntryHoursFooter(entries: TimeEntry[]) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const byStatus = new Map<number, number>();
  let total = 0;
  for (const entry of entries) {
    if (entry.adjustment || entry.status === entryStatuses.leaveRejected) continue;
    const increments = Math.round(Number(entry.hours) * 100);
    total += increments;
    byStatus.set(entry.status, (byStatus.get(entry.status) ?? 0) + increments);
  }

  const duration = (increments: number) =>
    t(($) => $.hoursAmount, { hours: formatNumber(increments / 100, locale) });
  const totalLabel = t(
    ($) => $[entries.some((entry) => entry.adjustment) ? 'currentPeriodHours' : 'hoursInView'],
  );
  const summaryLabel = t(($) => $.hoursSummary);
  const statuses = (
    <dl className="m-0 flex flex-wrap gap-x-3 gap-y-1 text-xs whitespace-normal">
      {shownStatuses.map(({ key, status }) => {
        const amount = byStatus.get(status);
        return (
          amount !== undefined && (
            <div className="inline-flex items-baseline gap-1" key={key}>
              <dt className="font-normal text-muted-foreground">{t(($) => $[key])}</dt>
              <dd className="m-0 font-medium whitespace-nowrap tabular-nums">{duration(amount)}</dd>
            </div>
          )
        );
      })}
    </dl>
  );

  return {
    renderRows: (visibleColumnCount: number) => (
      <TableRow aria-label={summaryLabel}>
        <TableHead scope="row" colSpan={visibleColumnCount - 2} className="h-9 px-3 py-2">
          {totalLabel}
        </TableHead>
        <TableCell className="px-3 py-2 font-semibold tabular-nums">{duration(total)}</TableCell>
        <TableCell className="px-3 py-2">{statuses}</TableCell>
      </TableRow>
    ),
    mobile: (
      <section aria-label={summaryLabel} className="space-y-1.5 border-t border-border px-3 pt-2">
        <p className="m-0 flex items-baseline justify-between gap-2 font-medium">
          <span>{totalLabel}</span>
          <span className="font-semibold tabular-nums">{duration(total)}</span>
        </p>
        {statuses}
      </section>
    ),
  };
}

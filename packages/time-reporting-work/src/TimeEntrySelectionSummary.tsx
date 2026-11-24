import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import type { TimeEntry } from './api';

export function TimeEntrySelectionSummary({ entries }: { entries: readonly TimeEntry[] }) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const hundredths = entries.reduce(
    (total, entry) => total + Math.round(Number(entry.hours) * 100),
    0,
  );

  return (
    <span role="status" className="text-sm tabular-nums text-muted-foreground">
      {t(($) => $.entriesSelected, {
        count: entries.length,
        hours: formatNumber(hundredths / 100, locale),
      })}
    </span>
  );
}

import { ChevronLeftIcon, ChevronRightIcon } from 'lucide-react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { nextReportingMonth } from './reporting-dates';

export function ReportingMonthPicker({
  month,
  onMonthChange,
}: {
  month: string;
  onMonthChange: (month: string) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const previous = nextReportingMonth(month, -1);
  const next = nextReportingMonth(month, 1);
  const monthLabel = new Intl.DateTimeFormat(locale, {
    month: 'long',
    year: 'numeric',
    timeZone: 'UTC',
  }).format(new Date(`${month}T00:00:00Z`));

  return (
    <div
      className="flex w-fit flex-wrap items-center gap-2 rounded-lg border border-border bg-card p-1"
      role="group"
      aria-label={t(($) => $.month)}
    >
      <Button
        type="button"
        variant="ghost"
        size="icon-sm"
        aria-label={t(($) => $.previousMonth)}
        disabled={!previous}
        onClick={() => previous && onMonthChange(previous)}
      >
        <ChevronLeftIcon aria-hidden="true" />
      </Button>
      <time dateTime={month.slice(0, 7)} className="px-1 text-sm font-medium">
        {monthLabel}
      </time>
      <Button
        type="button"
        variant="ghost"
        size="icon-sm"
        aria-label={t(($) => $.nextMonth)}
        disabled={!next}
        onClick={() => next && onMonthChange(next)}
      >
        <ChevronRightIcon aria-hidden="true" />
      </Button>
    </div>
  );
}

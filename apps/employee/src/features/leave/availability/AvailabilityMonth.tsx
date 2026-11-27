import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { cn } from '@umbrine/ui/lib/utils';
import type { WorkingCalendar } from '../../working-calendar/api';
import {
  calendarMonths,
  mondayFirst,
  type CalendarDay,
} from '../../working-calendar/calendar-dates';
import { dayStyles } from '../../working-calendar/day-styles';
import { formatAbsenceDates } from '../leave-presentation';
import type { AvailabilityKind, AvailabilityPeriod } from './availability-periods';

const markers: Record<AvailabilityKind, string> = {
  calendarPendingLeave: 'border-2 border-dashed border-current text-muted-foreground',
  calendarConfirmedLeave: 'bg-primary',
  calendarReportedSickness: 'rounded-[2px] bg-destructive',
  calendarCoworkerPending: 'border-2 border-dashed border-current text-muted-foreground',
  calendarCoworkerUnavailable: 'bg-primary',
};

function Marker({ kind }: { kind: AvailabilityKind }) {
  return (
    <span
      aria-hidden="true"
      className={cn('inline-block size-2.5 shrink-0 rounded-full', markers[kind])}
    />
  );
}

export function AvailabilityMonth({
  workingCalendar,
  month,
  monthLabel,
  today,
  periods,
  kinds,
  missingProfile,
}: {
  workingCalendar: WorkingCalendar;
  month: string;
  monthLabel: string;
  today: string;
  periods: AvailabilityPeriod[];
  kinds: AvailabilityKind[];
  missingProfile?: boolean;
}) {
  const { t } = useTranslation('leave');
  const { t: employee } = useTranslation('employee');
  const locale = useLocale();
  const selected = new Date(`${month}T00:00:00Z`);
  const { weeks } = calendarMonths(
    selected.getUTCFullYear(),
    workingCalendar.workingDays,
    workingCalendar.holidays,
  )[selected.getUTCMonth()]!;
  const lastDay = new Date(Date.UTC(selected.getUTCFullYear(), selected.getUTCMonth() + 1, 0))
    .toISOString()
    .slice(0, 10);
  const visible = periods.filter(({ startOn, endOn }) => startOn <= lastDay && endOn >= month);
  const fullDate = new Intl.DateTimeFormat(locale, { dateStyle: 'full', timeZone: 'UTC' });
  const weekday = new Intl.DateTimeFormat(locale, { weekday: 'short', timeZone: 'UTC' });
  const fullWeekday = new Intl.DateTimeFormat(locale, { weekday: 'long', timeZone: 'UTC' });
  const dayLabels = {
    working: employee(($) => $['handbook.calendar.workingDay']),
    off: employee(($) => $['handbook.calendar.dayOff']),
    holiday: employee(($) => $['handbook.calendar.holiday']),
    holidayOnDayOff: employee(($) => $['handbook.calendar.holidayOnDayOff']),
    observedHoliday: employee(($) => $['handbook.calendar.observedHoliday']),
  };

  return (
    <div className="working-calendar grid min-w-0 gap-4 md:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
      <div className="min-w-0 rounded-xl border border-border bg-card p-2 sm:p-4">
        <table className="w-full table-fixed border-separate border-spacing-1">
          <caption className="sr-only">{monthLabel}</caption>
          <thead>
            <tr>
              {mondayFirst.map((day) => {
                const date = new Date(Date.UTC(2024, 0, 7 + day));
                return (
                  <th
                    key={day}
                    scope="col"
                    className="pb-2 text-center text-xs font-medium text-muted-foreground"
                  >
                    <span className="sr-only">{fullWeekday.format(date)}</span>
                    <span aria-hidden="true">{weekday.format(date)}</span>
                  </th>
                );
              })}
            </tr>
          </thead>
          <tbody>
            {weeks.map((week, index) => (
              <tr key={index}>
                {week.map((day, column) => (
                  <td key={column} className="p-0 align-top">
                    {day && (
                      <AvailabilityDay
                        day={day}
                        dateLabel={fullDate.format(day.date)}
                        calendarLabel={dayLabels[day.kind]}
                        periods={visible}
                        isToday={day.key === today}
                      />
                    )}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
        <ul
          aria-label={t(($) => $.calendarLegend)}
          className="m-0 mt-2 flex list-none flex-wrap gap-x-4 gap-y-2 px-1 text-xs text-muted-foreground"
        >
          {kinds.map((kind) => (
            <li key={kind} className="flex items-center gap-1.5">
              <Marker kind={kind} />
              {t(($) => $[kind])}
            </li>
          ))}
          {(['off', 'holiday', 'holidayOnDayOff', 'observedHoliday'] as const).map((kind) => (
            <li key={kind} className="flex items-center gap-1.5">
              <span aria-hidden="true" className={cn('size-3 rounded-sm', dayStyles[kind])} />
              {dayLabels[kind]}
            </li>
          ))}
        </ul>
      </div>
      <section
        className="min-w-0 self-start rounded-xl border border-border bg-card"
        aria-label={t(($) => $.calendarAbsences)}
      >
        <h3 className="m-0 border-b border-border px-4 py-3 text-sm font-semibold">
          {t(($) => $.calendarAbsences)}
        </h3>
        {missingProfile || visible.length === 0 ? (
          <p className="m-0 px-4 py-4 text-sm text-muted-foreground">
            {missingProfile ? t(($) => $.calendarNoPersonnelLink) : t(($) => $.calendarNoAbsences)}
          </p>
        ) : (
          <ul className="m-0 list-none divide-y divide-border p-0">
            {visible.map(({ kind, startOn, endOn, isPartialDay, hours, ongoing }, index) => (
              <li key={index} className="grid gap-1 px-4 py-3 text-sm">
                <div className="flex items-center gap-2 font-medium">
                  <Marker kind={kind} />
                  {t(($) => $[kind])}
                </div>
                <div className="text-muted-foreground">
                  {formatAbsenceDates(locale, { startOn, endOn })}
                  {ongoing && <> · {t(($) => $.ongoing)}</>}
                  {isPartialDay && (
                    <>
                      {' '}
                      ·{' '}
                      {hours == null
                        ? t(($) => $.calendarPartialDay)
                        : t(($) => $.hoursAmount, { hours: formatNumber(hours, locale) })}
                    </>
                  )}
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}

function AvailabilityDay({
  day,
  dateLabel,
  calendarLabel,
  periods,
  isToday,
}: {
  day: CalendarDay;
  dateLabel: string;
  calendarLabel: string;
  periods: AvailabilityPeriod[];
  isToday: boolean;
}) {
  const { t } = useTranslation('leave');
  const entries = periods.filter(({ startOn, endOn }) => startOn <= day.key && day.key <= endOn);
  const kinds = [...new Set(entries.map(({ kind }) => kind))];
  const label = [
    dateLabel,
    day.holidayName,
    calendarLabel,
    ...kinds.map((kind) => t(($) => $[kind])),
    entries.some(({ isPartialDay }) => isPartialDay) && t(($) => $.calendarPartialDay),
  ]
    .filter(Boolean)
    .join(' · ');

  return (
    <div
      className={cn(
        'grid min-h-12 min-w-0 content-between gap-1 rounded-md bg-background p-1 ring-1 ring-border ring-inset sm:min-h-16 sm:p-1.5',
        day.kind === 'off' && 'bg-secondary/50',
        isToday && 'ring-2 ring-primary',
      )}
      title={label}
    >
      <time dateTime={day.key} aria-current={isToday ? 'date' : undefined}>
        <span className="sr-only">{label}</span>
        <span
          aria-hidden="true"
          className={cn(
            'inline-flex size-5 items-center justify-center rounded text-xs tabular-nums sm:size-6',
            dayStyles[day.kind],
          )}
        >
          {day.number}
        </span>
      </time>
      {day.holidayName && (
        <span aria-hidden="true" className="hidden truncate text-xs text-muted-foreground sm:block">
          {day.holidayName}
        </span>
      )}
      {kinds.length > 0 && (
        <div className="flex min-w-0 flex-wrap gap-0.5 px-0.5 pb-0.5 sm:gap-1">
          {kinds.map((kind) => (
            <Marker key={kind} kind={kind} />
          ))}
        </div>
      )}
    </div>
  );
}

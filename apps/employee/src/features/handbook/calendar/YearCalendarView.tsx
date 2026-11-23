import { useQuery } from '@tanstack/react-query';
import { GlobeIcon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { loadWorkingCalendar, type WorkingCalendar } from './api';
import { CalendarMonth, dayStyles } from './CalendarMonth';
import { calendarMonths, organizationYear, type CalendarDayKind } from './calendar-year';
import './calendar-colors.css';

export function YearCalendarView({
  organizationSlug,
  requestedYear,
  onYearSelect,
}: {
  organizationSlug: string;
  requestedYear: number | undefined;
  onYearSelect: (year: number) => void;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('employee');
  const calendar = useQuery({
    queryKey: ['working-calendar', user.id, organizationSlug],
    queryFn: () => loadWorkingCalendar(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <PageLayout>
      <h1 className="m-0">{t(($) => $['handbook.calendar.title'])}</h1>
      <QueryContent state={calendar} loading={t(($) => $['handbook.calendar.loading'])}>
        {(data) => (
          <SavedYearCalendar
            calendar={data}
            requestedYear={requestedYear}
            onYearSelect={onYearSelect}
          />
        )}
      </QueryContent>
    </PageLayout>
  );
}

function SavedYearCalendar({
  calendar,
  requestedYear,
  onYearSelect,
}: {
  calendar: WorkingCalendar;
  requestedYear: number | undefined;
  onYearSelect: (year: number) => void;
}) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const currentYear = organizationYear(calendar.timeZoneId);
  const year = requestedYear === currentYear + 1 ? requestedYear : currentYear;
  const years = [currentYear, currentYear + 1];
  const months = calendarMonths(year, calendar.workingDays, calendar.holidays);
  const namedHolidays = months
    .flatMap((month) => month.weeks.flat())
    .flatMap((day) => (day?.holidayName ? [day] : []));
  const kinds: CalendarDayKind[] = [
    'working',
    'off',
    'holiday',
    'holidayOnDayOff',
    'observedHoliday',
  ];
  const labels = {
    working: t(($) => $['handbook.calendar.workingDay']),
    off: t(($) => $['handbook.calendar.dayOff']),
    holiday: t(($) => $['handbook.calendar.holiday']),
    holidayOnDayOff: t(($) => $['handbook.calendar.holidayOnDayOff']),
    observedHoliday: t(($) => $['handbook.calendar.observedHoliday']),
  };
  const dateOptions = { timeZone: 'UTC', calendar: 'gregory' };
  const monthFormat = new Intl.DateTimeFormat(locale, { ...dateOptions, month: 'long' });
  const dayFormat = new Intl.DateTimeFormat(locale, { ...dateOptions, dateStyle: 'full' });
  const weekdayFormat = new Intl.DateTimeFormat(locale, { ...dateOptions, weekday: 'long' });
  const shortWeekdayFormat = new Intl.DateTimeFormat(locale, {
    ...dateOptions,
    weekday: 'short',
  });
  const hasHolidays = calendar.holidays.some(
    ({ date, observedOn }) => date.startsWith(`${year}-`) || observedOn?.startsWith(`${year}-`),
  );

  return (
    <section
      className="handbook-calendar space-y-4"
      aria-label={t(($) => $['handbook.calendar.calendarYear'], { year })}
    >
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div
          className="inline-flex gap-1 rounded-lg border border-border bg-card p-1"
          role="group"
          aria-label={t(($) => $['handbook.calendar.chooseYear'])}
        >
          {years.map((choice) => (
            <Button
              key={choice}
              type="button"
              className="min-w-16"
              variant={choice === year ? 'default' : 'ghost'}
              aria-pressed={choice === year}
              onClick={() => onYearSelect(choice)}
            >
              {choice}
            </Button>
          ))}
        </div>
        <p className="m-0 inline-flex items-center gap-2 text-sm text-muted-foreground">
          <GlobeIcon className="size-4" aria-hidden="true" />
          {calendar.timeZoneId}
        </p>
      </div>
      <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <ul
          className="m-0 flex list-none flex-wrap gap-x-5 gap-y-2 p-0 text-sm text-muted-foreground"
          aria-label={t(($) => $['handbook.calendar.legend'])}
        >
          {kinds.map((kind) => (
            <li key={kind} className="inline-flex items-center gap-2">
              <span aria-hidden="true" className={`size-4 rounded ${dayStyles[kind]}`} />
              {labels[kind]}
            </li>
          ))}
        </ul>
        {!hasHolidays && (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['handbook.calendar.noHolidays'], { year })}
          </p>
        )}
      </div>
      <div className="grid gap-3 @min-[30rem]:grid-cols-2 @min-[45rem]:grid-cols-3 @min-[60rem]:grid-cols-4">
        {months.map((month) => (
          <CalendarMonth
            key={month.first.toISOString()}
            month={month}
            dayFormat={dayFormat}
            monthFormat={monthFormat}
            weekdayFormat={weekdayFormat}
            shortWeekdayFormat={shortWeekdayFormat}
            labels={labels}
          />
        ))}
      </div>
      {namedHolidays.length > 0 && (
        <ul className="m-0 list-none divide-y divide-border rounded-xl border border-border bg-card p-0 text-sm">
          {namedHolidays.map((day) => (
            <li key={day.key} className="flex flex-wrap gap-x-3 gap-y-1 px-4 py-2">
              <time dateTime={day.key} className="font-medium">
                {dayFormat.format(day.date)}
              </time>
              <span>{day.holidayName}</span>
              <span className="text-muted-foreground">{labels[day.kind]}</span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

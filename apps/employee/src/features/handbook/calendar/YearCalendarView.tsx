import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { CalendarDaysIcon, GlobeIcon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { loadWorkingCalendar, type WorkingCalendar } from './api';
import { CalendarMonth, dayStyles } from './CalendarMonth';
import { calendarMonths, organizationYear, type CalendarDayKind } from './calendar-year';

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
    <div className="space-y-5">
      <Link
        to="/organizations/$organizationSlug/handbook"
        params={{ organizationSlug }}
        className="flex w-fit items-center gap-2 text-sm font-medium text-muted-foreground hover:text-foreground"
      >
        <CalendarDaysIcon className="size-4" aria-hidden="true" />
        {t(($) => $['handbook.title'])}
      </Link>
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
    </div>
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
  const kinds: CalendarDayKind[] = ['working', 'off', 'holiday'];
  const labels = {
    working: t(($) => $['handbook.calendar.workingDay']),
    off: t(($) => $['handbook.calendar.dayOff']),
    holiday: t(($) => $['handbook.calendar.holiday']),
  };
  const dateOptions = { timeZone: 'UTC', calendar: 'gregory' };
  const monthFormat = new Intl.DateTimeFormat(locale, { ...dateOptions, month: 'long' });
  const dayFormat = new Intl.DateTimeFormat(locale, { ...dateOptions, dateStyle: 'full' });
  const weekdayFormat = new Intl.DateTimeFormat(locale, { ...dateOptions, weekday: 'long' });
  const shortWeekdayFormat = new Intl.DateTimeFormat(locale, {
    ...dateOptions,
    weekday: 'short',
  });
  const hasHolidays = calendar.holidays.some((date) => date.startsWith(`${year}-`));

  return (
    <section
      className="space-y-4"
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
              <span
                aria-hidden="true"
                className={`size-4 rounded border border-border ${dayStyles[kind]}`}
              />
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
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
        {calendarMonths(year, calendar.workingDays, calendar.holidays).map((month) => (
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
    </section>
  );
}

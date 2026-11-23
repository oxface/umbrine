import { mondayFirst, type CalendarDayKind, type CalendarMonthData } from './calendar-year';

export const dayStyles: Record<CalendarDayKind, string> = {
  working: 'bg-background text-foreground ring-1 ring-border ring-inset',
  off: 'bg-secondary text-secondary-foreground ring-1 ring-muted-foreground/60 ring-inset',
  holiday: 'bg-primary font-semibold text-primary-foreground',
  holidayOnDayOff:
    'bg-(--calendar-holiday-on-day-off) font-semibold text-[color:var(--calendar-holiday-on-day-off-text)]',
  observedHoliday:
    'bg-(--calendar-observed-holiday) font-semibold text-[color:var(--calendar-observed-holiday-text)] outline-1 -outline-offset-3 outline-dashed outline-current',
};

export function CalendarMonth({
  month,
  monthFormat,
  dayFormat,
  weekdayFormat,
  shortWeekdayFormat,
  labels,
}: {
  month: CalendarMonthData;
  monthFormat: Intl.DateTimeFormat;
  dayFormat: Intl.DateTimeFormat;
  weekdayFormat: Intl.DateTimeFormat;
  shortWeekdayFormat: Intl.DateTimeFormat;
  labels: Record<CalendarDayKind, string>;
}) {
  return (
    <div className="min-w-0 rounded-xl border border-border bg-card px-3 pb-3 sm:px-4 sm:pb-4">
      <table className="w-full table-fixed border-separate border-spacing-x-0.5 border-spacing-y-0.5 text-center">
        <caption className="py-3 text-left text-sm font-semibold text-foreground sm:py-4">
          {monthFormat.format(month.first)}
        </caption>
        <thead>
          <tr>
            {mondayFirst.map((day) => {
              const date = new Date(Date.UTC(2024, 0, 7 + day));
              return (
                <th
                  key={day}
                  scope="col"
                  className="pb-2 text-xs font-normal text-muted-foreground"
                >
                  <span className="sr-only">{weekdayFormat.format(date)}</span>
                  <span aria-hidden="true">{shortWeekdayFormat.format(date)}</span>
                </th>
              );
            })}
          </tr>
        </thead>
        <tbody>
          {month.weeks.map((week, index) => (
            <tr key={index}>
              {week.map((day, column) => {
                const label =
                  day &&
                  [dayFormat.format(day.date), day.holidayName, labels[day.kind]]
                    .filter(Boolean)
                    .join(' · ');
                return (
                  <td key={column} className="p-0">
                    {day && (
                      <time
                        dateTime={day.key}
                        title={label}
                        className={`flex min-h-7 items-center justify-center rounded-md text-xs tabular-nums ${dayStyles[day.kind]}`}
                      >
                        <span className="sr-only">{label}</span>
                        <span aria-hidden="true">{day.number}</span>
                      </time>
                    )}
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export const mondayFirst = [1, 2, 3, 4, 5, 6, 0];

export type CalendarDayKind = 'working' | 'off' | 'holiday';

export type CalendarDay = {
  date: Date;
  key: string;
  number: number;
  kind: CalendarDayKind;
};

export function organizationYear(timeZone: string, now = new Date()) {
  return Number(
    new Intl.DateTimeFormat('en', {
      calendar: 'gregory',
      numberingSystem: 'latn',
      timeZone,
      year: 'numeric',
    }).format(now),
  );
}

export function calendarMonths(year: number, workingDays: number[], holidays: string[]) {
  const working = new Set(workingDays);
  const holidayDates = new Set(holidays);
  return Array.from({ length: 12 }, (_, month) => {
    const first = new Date(Date.UTC(year, month, 1));
    const dayCount = new Date(Date.UTC(year, month + 1, 0)).getUTCDate();
    const offset = (first.getUTCDay() + 6) % 7;
    const days = Array.from({ length: dayCount }, (_, index): CalendarDay => {
      const number = index + 1;
      const date = new Date(Date.UTC(year, month, number));
      const key = date.toISOString().slice(0, 10);
      return {
        date,
        key,
        number,
        kind: holidayDates.has(key) ? 'holiday' : working.has(date.getUTCDay()) ? 'working' : 'off',
      };
    });

    const weeks = Array.from({ length: Math.ceil((offset + dayCount) / 7) }, (_, week) =>
      Array.from({ length: 7 }, (_, day) => days[week * 7 + day - offset]),
    );
    return { first, weeks };
  });
}

export type CalendarMonthData = ReturnType<typeof calendarMonths>[number];

import type { components } from '@umbrine/api-client/schema';

export const mondayFirst = [1, 2, 3, 4, 5, 6, 0];

export type CalendarDayKind = 'working' | 'off' | 'holiday' | 'holidayOnDayOff' | 'observedHoliday';

export type CalendarDay = {
  date: Date;
  key: string;
  number: number;
  kind: CalendarDayKind;
  holidayName?: string;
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

export function organizationDate(timeZone: string, now = new Date()) {
  const parts = new Intl.DateTimeFormat('en', {
    calendar: 'gregory',
    numberingSystem: 'latn',
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(now);
  const { year, month, day } = Object.fromEntries(parts.map(({ type, value }) => [type, value]));
  return `${year}-${month}-${day}`;
}

export function calendarMonths(
  year: number,
  workingDays: number[],
  holidays: components['schemas']['CalendarHoliday'][],
) {
  const working = new Set(workingDays);
  const byDate = new Map(holidays.map((holiday) => [holiday.date, holiday]));
  const observedDates = new Map(
    holidays.flatMap((holiday) =>
      holiday.observedOn ? [[holiday.observedOn, holiday] as const] : [],
    ),
  );
  return Array.from({ length: 12 }, (_, month) => {
    const first = new Date(Date.UTC(year, month, 1));
    const dayCount = new Date(Date.UTC(year, month + 1, 0)).getUTCDate();
    const offset = (first.getUTCDay() + 6) % 7;
    const days = Array.from({ length: dayCount }, (_, index): CalendarDay => {
      const number = index + 1;
      const date = new Date(Date.UTC(year, month, number));
      const key = date.toISOString().slice(0, 10);
      const original = byDate.get(key);
      const observed = observedDates.get(key);
      const normallyWorking = working.has(date.getUTCDay());
      let kind: CalendarDayKind = normallyWorking ? 'working' : 'off';
      if (original) kind = normallyWorking ? 'holiday' : 'holidayOnDayOff';
      if (observed) kind = 'observedHoliday';

      return { date, key, number, kind, holidayName: (original ?? observed)?.name ?? undefined };
    });

    const weeks = Array.from({ length: Math.ceil((offset + dayCount) / 7) }, (_, week) =>
      Array.from({ length: 7 }, (_, day) => days[week * 7 + day - offset]),
    );
    return { first, weeks };
  });
}

export type CalendarMonthData = ReturnType<typeof calendarMonths>[number];

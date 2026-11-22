export const weekdays = [1, 2, 3, 4, 5, 6, 0];

export function weekdayLabel(locale: string, day: number, weekday: 'short' | 'long' = 'long') {
  return new Intl.DateTimeFormat(locale, { weekday, timeZone: 'UTC' }).format(
    Date.UTC(2024, 0, 7 + day),
  );
}

export function holidayLabel(locale: string, date: string) {
  return new Intl.DateTimeFormat(locale, { dateStyle: 'long', timeZone: 'UTC' }).format(
    new Date(`${date}T00:00:00Z`),
  );
}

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

export function isCalendarDate(date: string) {
  const parsed = new Date(`${date}T00:00:00Z`);
  return (
    /^\d{4}-\d{2}-\d{2}$/.test(date) &&
    !date.startsWith('0000') &&
    !Number.isNaN(parsed.getTime()) &&
    parsed.toISOString().slice(0, 10) === date
  );
}

export function isWorkingWeekday(date: string, workingDays: number[]) {
  return workingDays.includes(new Date(`${date}T00:00:00Z`).getUTCDay());
}

export function dateInYear(date: string, year: string) {
  const target = `${year}${date.slice(4)}`;
  return isCalendarDate(target) ? target : '';
}

export function nextAvailableWorkingDay(
  date: string,
  workingDays: number[],
  occupied: Set<string>,
) {
  if (workingDays.length === 0) return undefined;
  const next = new Date(`${date}T00:00:00Z`);
  while (next.getUTCFullYear() <= 9999) {
    next.setUTCDate(next.getUTCDate() + 1);
    if (next.getUTCFullYear() > 9999) break;
    const candidate = next.toISOString().slice(0, 10);
    if (workingDays.includes(next.getUTCDay()) && !occupied.has(candidate)) return candidate;
  }
}

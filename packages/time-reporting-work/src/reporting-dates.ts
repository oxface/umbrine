const firstMonth = '0001-01-01';
const lastMonth = '9999-12-01';

export function isReportingMonth(value: unknown): value is string {
  return (
    typeof value === 'string' &&
    /^\d{4}-(?:0[1-9]|1[012])-01$/.test(value) &&
    value >= firstMonth &&
    value <= lastMonth
  );
}

export function nextReportingMonth(value: string, offset: number) {
  const date = new Date(`${value}T00:00:00Z`);
  date.setUTCMonth(date.getUTCMonth() + offset);
  const month = date.toISOString().slice(0, 10);
  return isReportingMonth(month) ? month : undefined;
}

export function lastWorkDateInMonth(month: string) {
  const date = new Date(`${month}T00:00:00Z`);
  date.setUTCMonth(date.getUTCMonth() + 1, 0);
  return date.toISOString().slice(0, 10);
}

export function formatReportingMonth(locale: string, month: string) {
  return new Intl.DateTimeFormat(locale, {
    month: 'long',
    year: 'numeric',
    timeZone: 'UTC',
  }).format(new Date(`${month}T00:00:00Z`));
}

export function formatWorkDate(locale: string, date: string) {
  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(
    new Date(`${date}T00:00:00Z`),
  );
}

export const maxReportingMonths = 3;
const lastWorkDate = '9999-12-31';

export type ReportingDateRange = { from: string; to: string };
export type ReportingSpan = 'month' | 'week' | 'custom';

export function reportingMonthFor(date: string) {
  return `${date.slice(0, 7)}-01`;
}

export function reportingMonthRange(month: string): ReportingDateRange {
  return { from: month, to: lastWorkDateInMonth(month) };
}

export function workDateInReportingMonth(month: string, today: string) {
  return reportingMonthFor(today) === month ? today : month;
}

export function weekContaining(workDate: string): ReportingDateRange {
  const start = new Date(`${workDate}T00:00:00Z`);
  start.setUTCDate(start.getUTCDate() - ((start.getUTCDay() + 6) % 7));
  const end = new Date(start);
  end.setUTCDate(end.getUTCDate() + 6);

  return {
    from: start.getUTCFullYear() < 1 ? firstMonth : start.toISOString().slice(0, 10),
    to: end.getUTCFullYear() > 9999 ? lastWorkDate : end.toISOString().slice(0, 10),
  };
}

export function isWorkDate(value: string) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value) || value < firstMonth || value > lastWorkDate)
    return false;

  const time = new Date(`${value}T00:00:00Z`);
  return Number.isFinite(time.valueOf()) && time.toISOString().slice(0, 10) === value;
}

export function reportingMonthsInRange({ from, to }: ReportingDateRange) {
  if (!isWorkDate(from) || !isWorkDate(to) || from > to) return [];

  const months: string[] = [];
  const last = reportingMonthFor(to);
  let month: string | undefined = reportingMonthFor(from);
  while (month && months.length < maxReportingMonths) {
    months.push(month);
    if (month === last) return months;

    month = nextReportingMonth(month, 1);
  }

  return [];
}

import type { AbsenceDetail, AbsencePeriod } from './api';

export const statusLabels = {
  Pending: 'pending',
  Confirmed: 'confirmed',
  Reported: 'reported',
  Rejected: 'rejected',
  Cancelled: 'cancelled',
} as const satisfies Record<AbsenceDetail['status'], string>;

export const kindLabels = {
  Leave: 'plannedLeave',
  Sickness: 'sickness',
} as const satisfies Record<AbsenceDetail['kind'], string>;

export function formatAbsenceDates(
  locale: string,
  period: Pick<AbsencePeriod, 'startOn' | 'endOn'>,
) {
  const format = new Intl.DateTimeFormat(locale, {
    dateStyle: 'medium',
    timeZone: 'UTC',
  });
  const start = new Date(`${period.startOn}T00:00:00Z`);

  return period.endOn && period.endOn !== period.startOn
    ? format.formatRange(start, new Date(`${period.endOn}T00:00:00Z`))
    : format.format(start);
}

import type { ReportingPeriod } from './api';

export function includesDay(period: ReportingPeriod, day: string) {
  return !period.cancelledAt && period.startsOn <= day && (!period.endsOn || period.endsOn >= day);
}

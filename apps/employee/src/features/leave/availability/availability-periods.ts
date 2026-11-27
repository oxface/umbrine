import type { AbsenceDetail } from '../api';
import type { ColleaguePeriod } from './useColleagueAvailability';

export type AvailabilityKind =
  | 'calendarPendingLeave'
  | 'calendarConfirmedLeave'
  | 'calendarReportedSickness'
  | 'calendarCoworkerPending'
  | 'calendarCoworkerUnavailable';

export type AvailabilityPeriod = {
  startOn: string;
  endOn: string;
  kind: AvailabilityKind;
  isPartialDay: boolean;
  hours?: number | null;
  ongoing?: boolean;
};

export const ownKinds: AvailabilityKind[] = [
  'calendarPendingLeave',
  'calendarConfirmedLeave',
  'calendarReportedSickness',
];

export const colleagueKinds: AvailabilityKind[] = [
  'calendarCoworkerPending',
  'calendarCoworkerUnavailable',
];

const ownKindByStatus = {
  Pending: 'calendarPendingLeave',
  Confirmed: 'calendarConfirmedLeave',
  Reported: 'calendarReportedSickness',
  Rejected: null,
  Cancelled: null,
} as const satisfies Record<AbsenceDetail['status'], AvailabilityKind | null>;

export function ownAvailability(own: AbsenceDetail[], today: string): AvailabilityPeriod[] {
  return own
    .flatMap(({ period, status }) => {
      const kind = ownKindByStatus[status];
      if (!kind) return [];

      const { startOn, endOn, hours } = period;
      return [
        {
          startOn,
          endOn: endOn ?? (startOn > today ? startOn : today),
          kind,
          isPartialDay: hours != null,
          hours: hours == null ? undefined : Number(hours),
          ongoing: endOn == null,
        },
      ];
    })
    .sort((left, right) => left.startOn.localeCompare(right.startOn));
}

export function colleagueAvailability(periods: ColleaguePeriod[]): AvailabilityPeriod[] {
  return periods.map(({ startOn, endOn, isPartialDay, isPending }) => ({
    startOn,
    endOn,
    isPartialDay,
    kind: isPending ? 'calendarCoworkerPending' : 'calendarCoworkerUnavailable',
  }));
}

export function monthContaining(date: string) {
  return `${date.slice(0, 7)}-01`;
}

export function moveMonth(month: string, offset: number) {
  const date = new Date(`${month}T00:00:00Z`);
  date.setUTCMonth(date.getUTCMonth() + offset);
  return date.toISOString().slice(0, 10);
}

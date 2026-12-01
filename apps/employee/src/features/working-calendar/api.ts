import { client, parameters } from '@umbrine/api-client';

export function loadWorkingCalendar(organizationSlug: string, colleagueId?: string) {
  return client.GET(
    '/api/organizations/{organizationSlug}/personnel/absences/availability/working-calendar',
    { params: { ...parameters(organizationSlug), query: { colleagueId } } },
  );
}

export type WorkingCalendar = Awaited<ReturnType<typeof loadWorkingCalendar>>;

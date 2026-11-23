import { client, parameters } from '@umbrine/api-client';

export function loadWorkingCalendar(organizationSlug: string) {
  return client.GET('/api/organizations/{organizationSlug}/working-calendar', {
    params: parameters(organizationSlug),
  });
}

export type WorkingCalendar = Awaited<ReturnType<typeof loadWorkingCalendar>>;

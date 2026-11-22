import { client, parameters, unwrap } from '@umbrine/api-client';

export function loadWorkingCalendar(organizationSlug: string) {
  return unwrap(
    client.GET('/api/organizations/{organizationSlug}/working-calendar', {
      params: parameters(organizationSlug),
    }),
  );
}

export type WorkingCalendar = Awaited<ReturnType<typeof loadWorkingCalendar>>;

import { skipToken, useQuery } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import { useLeaveKey } from '../useLeaveWorkspace';

export type ColleaguePeriod = components['schemas']['ColleagueAvailabilityPeriod'];

export function useAvailabilityColleagues(organizationSlug: string) {
  return useQuery({
    queryKey: [...useLeaveKey(organizationSlug), 'availability-colleagues'],
    queryFn: () =>
      client.GET(
        '/api/organizations/{organizationSlug}/personnel/absences/availability/colleagues',
        {
          params: parameters(organizationSlug),
        },
      ),
    gcTime: 0,
    staleTime: 0,
    meta: { errorDisplay: 'inline' },
  });
}

export function useColleagueAvailability(
  organizationSlug: string,
  personId: string | undefined,
  month: string,
) {
  return useQuery({
    queryKey: [...useLeaveKey(organizationSlug), 'colleague-availability', personId, month],
    queryFn: personId
      ? () =>
          client.GET(
            '/api/organizations/{organizationSlug}/personnel/absences/availability/colleagues/{personId}',
            { params: { path: { organizationSlug, personId }, query: { month } } },
          )
      : skipToken,
    retry: false,
    gcTime: 0,
    staleTime: 0,
    meta: { errorDisplay: 'inline' },
  });
}

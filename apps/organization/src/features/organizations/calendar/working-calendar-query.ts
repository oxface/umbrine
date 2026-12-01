import { useAccount } from '@umbrine/auth';
import { reportingCoverageKey, reportingSettingsKey } from '../time-reporting/api';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, type SaveWorkingCalendar, type WorkingCalendar } from '../api';

export function workingCalendarQueryKey(userId: string, organizationSlug: string) {
  return ['working-calendar', userId, organizationSlug];
}

export function useWorkingCalendar(organizationSlug: string, includeLocations = false) {
  const { user } = useAccount();
  const client = useQueryClient();
  const sharedKey = workingCalendarQueryKey(user.id, organizationSlug);
  const queryKey = includeLocations ? [...sharedKey, 'configuration'] : sharedKey;
  const read = () =>
    includeLocations
      ? api.workingCalendarConfiguration(organizationSlug)
      : api.workingCalendar(organizationSlug);
  const calendar = useQuery({
    queryKey,
    queryFn: read,
    meta: { errorDisplay: 'inline' },
  });

  async function acceptCalendar(result: WorkingCalendar) {
    await client.cancelQueries({ queryKey });
    client.setQueryData(queryKey, result);
  }

  const save = useMutation({
    mutationFn: (body: SaveWorkingCalendar) => api.saveWorkingCalendar(organizationSlug, body),
    meta: { errorDisplay: 'inline' },
    onSuccess: async (result) => {
      await acceptCalendar(result);
      await Promise.all([
        client.invalidateQueries({ queryKey: sharedKey, exact: true }),
        client.invalidateQueries({ queryKey: ['organization', user.id, organizationSlug] }),
        client.invalidateQueries({ queryKey: ['history', user.id, organizationSlug] }),
        client.invalidateQueries({ queryKey: reportingCoverageKey(user.id, organizationSlug) }),
        client.invalidateQueries({ queryKey: reportingSettingsKey(user.id, organizationSlug) }),
      ]);
    },
  });

  const reload = useMutation({
    mutationFn: read,
    meta: { errorDisplay: 'inline' },
    onSuccess: acceptCalendar,
  });

  return { calendar, save, reload };
}

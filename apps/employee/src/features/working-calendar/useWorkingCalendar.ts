import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { loadWorkingCalendar } from './api';

export function useWorkingCalendar(organizationSlug: string, colleagueId?: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: ['working-calendar', user.id, organizationSlug, colleagueId],
    queryFn: () => loadWorkingCalendar(organizationSlug, colleagueId),
    meta: { errorDisplay: 'inline' },
  });
}

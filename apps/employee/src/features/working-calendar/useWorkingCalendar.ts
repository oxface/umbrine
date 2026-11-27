import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { loadWorkingCalendar } from './api';

export function useWorkingCalendar(organizationSlug: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: ['working-calendar', user.id, organizationSlug],
    queryFn: () => loadWorkingCalendar(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
}

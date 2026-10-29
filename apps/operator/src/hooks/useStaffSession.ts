import { useQuery } from '@tanstack/react-query';
import { operatorClient } from '@umbrine/api-client/operator';
import { unwrap } from '@umbrine/api-client';
export function useStaffSession() {
  return useQuery({
    queryKey: ['staff-session'],
    queryFn: () => unwrap(operatorClient.GET('/api/session')),
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
}

import { queryOptions, useQuery, type QueryClient } from '@tanstack/react-query';
import { operatorClient } from '@umbrine/api-client/operator';
import { createCsrfMiddleware, unwrap } from '@umbrine/api-client';

export function staffSessionQueryOptions() {
  return queryOptions({
    queryKey: ['staff-session'],
    queryFn: ({ signal }) => unwrap(operatorClient.GET('/api/session', { signal })),
    staleTime: 60_000,
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
}

export function useStaffSession() {
  return useQuery(staffSessionQueryOptions());
}

export function configureStaffSession(queryClient: QueryClient) {
  const middleware = createCsrfMiddleware(
    async () => (await queryClient.query(staffSessionQueryOptions())).csrfToken,
  );
  operatorClient.use(middleware);
  return () => operatorClient.eject(middleware);
}

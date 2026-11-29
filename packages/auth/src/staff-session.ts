import { queryOptions, useQuery, type QueryClient } from '@tanstack/react-query';
import { operatorClient } from '@umbrine/api-client/operator';
import { createCsrfMiddleware } from '@umbrine/api-client';

export function staffSessionQueryOptions() {
  return queryOptions({
    queryKey: ['staff-session'],
    queryFn: ({ signal }) => operatorClient.GET('/api/session', { signal }),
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
  let identity = queryClient.getQueryData(staffSessionQueryOptions().queryKey)?.id;
  const unsubscribe = queryClient.getQueryCache().subscribe((event) => {
    if (event.type !== 'updated' || event.query.queryKey[0] !== 'staff-session') return;
    const next = queryClient.getQueryData(staffSessionQueryOptions().queryKey)?.id;
    if (!next || next === identity) return;
    identity = next;
    // Business keys include the identity at index 1. Removing an old query also cancels
    // its deferred response, so it cannot restore a prior operator's cached snapshot.
    queryClient.removeQueries({
      predicate: (query) => query.queryKey[0] !== 'staff-session' && query.queryKey[1] !== next,
    });
  });
  return () => {
    unsubscribe();
    operatorClient.eject(middleware);
  };
}

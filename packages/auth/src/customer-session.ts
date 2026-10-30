import { queryOptions, useQuery, type QueryClient } from '@tanstack/react-query';
import { client, createCsrfMiddleware, unwrap } from '@umbrine/api-client';

export function sessionQueryOptions() {
  return queryOptions({
    meta: { errorDisplay: 'inline' },
    queryKey: ['session'],
    queryFn: ({ signal }) => unwrap(client.GET('/api/session', { signal })),
    staleTime: 60_000,
    retry: false,
  });
}

export function useSession() {
  return useQuery(sessionQueryOptions());
}

// Configure once at application startup, before mounting any routes or mutations.
export function configureCustomerSession(queryClient: QueryClient) {
  const middleware = createCsrfMiddleware(
    async () => (await queryClient.query(sessionQueryOptions())).csrfToken,
  );
  client.use(middleware);
  return () => client.eject(middleware);
}

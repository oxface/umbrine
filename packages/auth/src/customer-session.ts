import { queryOptions, useQuery, type QueryClient } from '@tanstack/react-query';
import { client, createCsrfMiddleware } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import { bindSessionLifecycle, type SessionEnvironment } from './session-lifecycle';

type CustomerSession = components['schemas']['SessionResponse'];

export function sessionQueryOptions() {
  return queryOptions({
    meta: { errorDisplay: 'inline' },
    queryKey: ['session'],
    queryFn: ({ signal }) => client.GET('/api/session', { signal }),
    staleTime: 60_000,
    // Returning to a document confirms the cookie session even within the freshness window.
    refetchOnWindowFocus: 'always',
    retry: false,
  });
}

export function useSession() {
  return useQuery(sessionQueryOptions());
}

// Configure once at application startup, before mounting any routes or mutations.
export function configureCustomerSession(
  queryClient: QueryClient,
  environment?: SessionEnvironment,
) {
  const middleware = createCsrfMiddleware(
    async () => (await queryClient.query(sessionQueryOptions())).csrfToken,
  );
  client.use(middleware);
  const release = bindSessionLifecycle(queryClient, {
    ...environment,
    channelName: 'umbrine.customer-session',
    sessionKey: sessionQueryOptions().queryKey,
    identify: (session: CustomerSession) => session.user.id,
  });

  return () => {
    release();
    client.eject(middleware);
  };
}

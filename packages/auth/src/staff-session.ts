import { queryOptions, useQuery, type QueryClient } from '@tanstack/react-query';
import { operatorClient } from '@umbrine/api-client/operator';
import { createCsrfMiddleware } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/operator-schema';
import { bindSessionLifecycle, type SessionEnvironment } from './session-lifecycle';

export { useSessionLifecycle } from './session-lifecycle';

type StaffSession = components['schemas']['StaffSession'];

export function staffSessionQueryOptions() {
  return queryOptions({
    queryKey: ['staff-session'],
    queryFn: ({ signal }) => operatorClient.GET('/api/session', { signal }),
    staleTime: 60_000,
    // Returning to a document confirms the cookie session even within the freshness window.
    refetchOnWindowFocus: 'always',
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
}

export function useStaffSession() {
  return useQuery(staffSessionQueryOptions());
}

// Configure once at application startup, before mounting any routes or mutations.
export function configureStaffSession(queryClient: QueryClient, environment?: SessionEnvironment) {
  const middleware = createCsrfMiddleware(
    async () => (await queryClient.query(staffSessionQueryOptions())).csrfToken,
  );
  operatorClient.use(middleware);
  const release = bindSessionLifecycle(queryClient, {
    ...environment,
    channelName: 'umbrine.staff-session',
    sessionKey: staffSessionQueryOptions().queryKey,
    identify: (session: StaffSession) => session.id,
  });

  return () => {
    release();
    operatorClient.eject(middleware);
  };
}

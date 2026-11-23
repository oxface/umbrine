import { queryOptions, useQuery } from '@tanstack/react-query';
import { useSession } from '@umbrine/auth';
import { ApiError, client, parameters } from '@umbrine/api-client';

export function projectPermissionsQueryOptions(
  userId: string | undefined,
  organizationSlug: string,
) {
  return queryOptions({
    queryKey: ['permissions', userId, organizationSlug],
    queryFn: () =>
      client.GET('/api/organizations/{organizationSlug}/permissions', {
        params: parameters(organizationSlug),
      }),
    enabled: !!userId,
    meta: { errorDisplay: 'inline' },
  });
}

export function useProjectPermissions(organizationSlug: string) {
  const session = useSession();
  const permissions = useQuery(
    projectPermissionsQueryOptions(session.data?.user.id, organizationSlug),
  );
  const status = permissions.error instanceof ApiError ? permissions.error.status : 0;
  const refused = status >= 400 && status < 500 && status !== 408 && status !== 429;
  return refused ? [] : (permissions.data ?? []);
}

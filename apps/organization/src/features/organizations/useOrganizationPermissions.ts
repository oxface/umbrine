import { useQuery } from '@tanstack/react-query';
import { useSession } from '@umbrine/auth';
import { api, ApiError } from './api';

export function useOrganizationPermissions(organizationSlug: string) {
  const session = useSession();
  const permissions = useQuery({
    queryKey: ['permissions', session.data?.user.id, organizationSlug],
    queryFn: () => api.permissions(organizationSlug),
    enabled: session.isSuccess,
    meta: { errorDisplay: 'inline' },
  });
  const status = permissions.error instanceof ApiError ? permissions.error.status : 0;
  const refused = status >= 400 && status < 500 && status !== 408 && status !== 429;
  return refused ? [] : (permissions.data ?? []);
}

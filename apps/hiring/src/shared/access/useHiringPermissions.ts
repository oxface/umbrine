import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { accessApi } from '@/shared/access/api';
import { hiringPermissions } from './hiring-permissions';
export function useHiringPermissions(organizationSlug: string) {
  const account = useAccount();
  const query = useQuery({
    queryKey: ['permissions', account.user.id, organizationSlug],
    queryFn: () => accessApi.permissions(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return { ...query, ...hiringPermissions(query.error ? [] : (query.data ?? [])) };
}

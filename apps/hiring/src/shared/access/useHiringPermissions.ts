import { useQuery } from '@tanstack/react-query';
import { useSession } from '@umbrine/auth';
import { accessApi } from '@/shared/access/api';
import { hiringPermissions } from './hiring-permissions';
export function useHiringPermissions(organizationSlug: string) {
  const userId = useSession().data?.user.id;
  const query = useQuery({
    queryKey: ['permissions', userId, organizationSlug],
    queryFn: () => accessApi.permissions(organizationSlug),
    enabled: !!userId,
    meta: { errorDisplay: 'inline' },
  });
  return { ...query, ...hiringPermissions(query.error ? [] : (query.data ?? [])) };
}

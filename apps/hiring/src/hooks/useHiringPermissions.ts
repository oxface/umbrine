import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { api } from '../api';
export function useHiringPermissions(organizationSlug: string) {
  const account = useAccount();
  const query = useQuery({
    queryKey: ['permissions', account.user.id, organizationSlug],
    queryFn: () => api.permissions(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return { ...query, canMaintain: query.data?.includes('hiring.criteria.maintain') ?? false };
}

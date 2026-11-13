import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { accessApi } from '@/shared/access/api';
export function useRoadmapAccess(organizationSlug: string) {
  const account = useAccount();
  const query = useQuery({
    queryKey: ['permissions', account.user.id, organizationSlug],
    queryFn: () => accessApi.permissions(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return {
    query,
    userId: account.user.id,
    allowed: query.data?.includes('growth.roadmap.manage-own') ?? false,
  };
}

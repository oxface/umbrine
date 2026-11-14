import { useAccount } from '@umbrine/auth';
import { useQuery } from '@tanstack/react-query';
import { accessApi } from '@/shared/access/api';

export function useMentoringAccess(organizationSlug: string) {
  const { user } = useAccount();
  const query = useQuery({
    queryKey: ['permissions', user.id, organizationSlug],
    queryFn: () => accessApi.permissions(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return {
    userId: user.id,
    query,
    coordinate: query.data?.includes('growth.mentoring.coordinate') ?? false,
    read: query.data?.includes('growth.roadmap.view-assigned') ?? false,
    shared:
      query.data?.some(
        (permission) =>
          permission === 'growth.roadmap.view-assigned' ||
          permission === 'growth.objective.approve-assigned',
      ) ?? false,
    approve: query.data?.includes('growth.objective.approve-assigned') ?? false,
    own: query.data?.includes('growth.roadmap.manage-own') ?? false,
  };
}

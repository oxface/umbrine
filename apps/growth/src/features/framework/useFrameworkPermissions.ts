import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { accessApi } from '@/shared/access/api';
export function useFrameworkPermissions(organizationSlug: string) {
  const account = useAccount();
  const query = useQuery({
    queryKey: ['permissions', account.user.id, organizationSlug],
    queryFn: () => accessApi.permissions(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const maintain = query.data?.includes('growth.framework.maintain') ?? false;
  return {
    maintain,
    view: maintain || (query.data?.includes('growth.framework.view') ?? false),
    query,
    userId: account.user.id,
  };
}

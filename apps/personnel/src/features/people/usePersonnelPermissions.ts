import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { api } from './api';
export function usePersonnelPermissions(organizationSlug: string) {
  const account = useAccount();
  const query = useQuery({
    queryKey: ['permissions', account.user.id, organizationSlug],
    queryFn: () => api.permissions(organizationSlug),
  });
  const canManage = query.data?.includes('personnel.people.manage') ?? false;
  const canLinkAccounts = query.data?.includes('personnel.people.link-accounts') ?? false;
  const canAssignHr = query.data?.includes('personnel.people.assign-hr') ?? false;
  const canManageAffiliations =
    query.data?.includes('personnel.people.manage-affiliations') ?? false;
  const canManageReportingLines =
    query.data?.includes('personnel.people.manage-reporting-lines') ?? false;
  return {
    query,
    canManage,
    canLinkAccounts,
    canAssignHr,
    canManageAffiliations,
    canManageReportingLines,
  };
}

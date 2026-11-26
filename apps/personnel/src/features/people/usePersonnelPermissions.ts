import { useQuery } from '@tanstack/react-query';
import { useSession } from '@umbrine/auth';
import { api } from './api';
export function usePersonnelPermissions(organizationSlug: string) {
  const session = useSession();
  const query = useQuery({
    queryKey: ['permissions', session.data?.user.id, organizationSlug],
    queryFn: () => api.permissions(organizationSlug),
    enabled: session.isSuccess,
  });
  const canManage = query.data?.includes('personnel.people.manage') ?? false;
  const canLinkAccounts = query.data?.includes('personnel.people.link-accounts') ?? false;
  const canAssignHr = query.data?.includes('personnel.people.assign-hr') ?? false;
  const canManageAffiliations =
    query.data?.includes('personnel.people.manage-affiliations') ?? false;
  const canManageReportingLines =
    query.data?.includes('personnel.people.manage-reporting-lines') ?? false;
  const canManageOnboarding = query.data?.includes('personnel.onboarding.manage') ?? false;
  const canMaintainOnboardingPresets =
    query.data?.includes('personnel.onboarding.maintain-presets') ?? false;
  const canMaintainOffboardingPresets =
    query.data?.includes('personnel.offboarding.maintain-presets') ?? false;
  return {
    query,
    canManage,
    canLinkAccounts,
    canAssignHr,
    canManageAffiliations,
    canManageReportingLines,
    canManageOnboarding,
    canMaintainOnboardingPresets,
    canMaintainOffboardingPresets,
  };
}

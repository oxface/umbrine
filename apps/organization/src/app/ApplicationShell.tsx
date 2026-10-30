import { useCustomerApplications } from '@umbrine/app-shell/customer-applications';
import { useQuery } from '@tanstack/react-query';
import { useSession } from '@umbrine/auth';
import { api } from '../features/organizations/api';
import { Outlet, useLocation, useNavigate } from '@tanstack/react-router';
import { OrganizationPortalShell } from '@umbrine/app-shell/organization-portal';

export function ApplicationShell() {
  const location = useLocation();
  const navigate = useNavigate();
  const session = useSession();
  const organizations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['organizations', session.data?.user.id],
    queryFn: api.organizations,
    enabled: session.isSuccess,
  });
  const organization = location.pathname.match(/^\/organizations\/([^/]+)/)?.[1];
  const { applications, currentApplication } = useCustomerApplications('organization', {
    organization: `${import.meta.env.VITE_ORGANIZATION_ORIGIN ?? ''}${organization ? `/organizations/${organization}` : '/'}`,
    personnel: `${import.meta.env.VITE_PERSONNEL_ORIGIN ?? ''}${organization ? `/organizations/${organization}/people` : '/'}`,
    hiring: `${import.meta.env.VITE_HIRING_ORIGIN ?? ''}${organization ? `/organizations/${organization}/criteria` : '/'}`,
  });
  return (
    <OrganizationPortalShell
      returnUrl={location.href}
      application={currentApplication.name}
      applications={applications}
      organizationNavigation={{
        organizations: organizations.data ?? [],
        currentSlug: organization,
        pending: organizations.isPending,
        failed: organizations.isError,
        onRetry: () => void organizations.refetch(),
        onSelect: (organizationSlug) =>
          void navigate({
            to: '/organizations/$organizationSlug',
            params: { organizationSlug },
          }),
        onManage: () => void navigate({ to: '/', search: { manage: true } }),
      }}
    >
      <Outlet />
    </OrganizationPortalShell>
  );
}

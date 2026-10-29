import { useCustomerApplications } from '@umbrine/app-shell/customer-applications';
import { ListChecksIcon, Settings2Icon } from 'lucide-react';
import { PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { useQuery } from '@tanstack/react-query';
import { useSession } from '@umbrine/auth';
import { api } from '../api';
import { Outlet, useLocation, useNavigate } from '@tanstack/react-router';
import { OrganizationPortalShell } from '@umbrine/app-shell/organization-portal';

export function ApplicationShell() {
  const { t } = useTranslation('hiring');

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
  const { applications, currentApplication } = useCustomerApplications('hiring', {
    organization: `${import.meta.env.VITE_ORGANIZATION_ORIGIN ?? ''}${organization ? `/organizations/${organization}` : '/'}`,
    personnel: `${import.meta.env.VITE_PERSONNEL_ORIGIN ?? ''}${organization ? `/organizations/${organization}/people` : '/'}`,
    hiring: `${import.meta.env.VITE_HIRING_ORIGIN ?? ''}${organization ? `/organizations/${organization}/criteria` : '/'}`,
  });
  return (
    <OrganizationPortalShell
      returnUrl={location.href}
      application={currentApplication.name}
      applications={applications}
      portalNavigation={
        organization && (
          <PortalNavigationMenu
            title={t(($) => $['hiring'])}
            items={[
              {
                id: 'criteria',
                label: t(($) => $['criteria']),
                icon: <ListChecksIcon aria-hidden="true" className="size-4" />,
                current:
                  location.pathname.includes('/criteria') &&
                  !location.pathname.includes('/settings/'),
                link: (
                  <Link
                    to="/organizations/$organizationSlug/criteria"
                    params={{ organizationSlug: organization }}
                  />
                ),
              },
              {
                id: 'defaults',
                label: t(($) => $['defaults.title']),
                icon: <Settings2Icon aria-hidden="true" className="size-4" />,
                current: location.pathname.includes('/settings/criteria'),
                link: (
                  <Link
                    to="/organizations/$organizationSlug/settings/criteria"
                    params={{ organizationSlug: organization }}
                  />
                ),
              },
            ]}
          />
        )
      }
      organizationNavigation={{
        organizations: organizations.data ?? [],
        currentSlug: organization,
        pending: organizations.isPending,
        failed: organizations.isError,
        onRetry: () => void organizations.refetch(),
        onSelect: (organizationSlug) =>
          void navigate({
            to: '/organizations/$organizationSlug/criteria',
            params: { organizationSlug },
          }),
        onManage: () =>
          window.location.assign(`${import.meta.env.VITE_ORGANIZATION_ORIGIN ?? ''}/?manage=true`),
      }}
    >
      <Outlet />
    </OrganizationPortalShell>
  );
}

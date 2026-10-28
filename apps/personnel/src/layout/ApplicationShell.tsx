import { useTranslation } from '@umbrine/i18n';
import { useQuery } from '@tanstack/react-query';
import { useSession } from '@umbrine/auth';
import { OrganizationSwitcher } from '@umbrine/app-shell/organization-switcher';
import { api } from '../api';
import { Link, Outlet, useLocation, useNavigate } from '@tanstack/react-router';
import { CustomerShell } from '@umbrine/app-shell/customer';

export function ApplicationShell() {
  const { t } = useTranslation('personnel');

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
  const applications = [
    {
      id: 'organization',
      name: t(($) => $['applicationShell.organization']),
      href: `${import.meta.env.VITE_ORGANIZATION_ORIGIN ?? ''}${organization ? `/organizations/${organization}` : '/'}`,
      current: false,
    },
    {
      id: 'personnel',
      name: t(($) => $['applicationShell.personnel']),
      href: `${import.meta.env.VITE_PERSONNEL_ORIGIN ?? ''}${organization ? `/organizations/${organization}/people` : '/'}`,
      current: true,
    },
  ];
  return (
    <CustomerShell
      returnUrl={location.href}
      application={t(($) => $['applicationShell.personnel'])}
      applications={applications}
      organizationNavigation={
        <OrganizationSwitcher
          organizations={organizations.data ?? []}
          currentSlug={organization}
          pending={organizations.isPending}
          failed={organizations.isError}
          onRetry={() => void organizations.refetch()}
          onSelect={(organizationSlug) =>
            void navigate({
              to: '/organizations/$organizationSlug/people',
              params: { organizationSlug },
            })
          }
          onManage={() => void navigate({ to: '/', search: { manage: true } })}
        />
      }
      brand={
        <Link to="/" className="brand" aria-label={t(($) => $['applicationShell.umbrineHome'])}>
          <span className="brand-mark" aria-hidden="true">
            u
          </span>
          <span className="hidden sm:inline">umbrine</span>
        </Link>
      }
    >
      <Outlet />
    </CustomerShell>
  );
}

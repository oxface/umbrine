import { Link, Outlet, useRouterState } from '@tanstack/react-router';
import { Building2Icon, GaugeIcon } from 'lucide-react';
import { AppShell } from '@umbrine/app-shell';
import { PortalAccountMenu } from '@umbrine/app-shell/account-menu';
import { PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { ApiError } from '@umbrine/api-client';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useTranslation } from '@umbrine/i18n';
import { useStaffSession } from '../hooks/useStaffSession';

export function WorkforceShell() {
  const { t } = useTranslation('operator');
  const session = useStaffSession();
  const path = useRouterState({ select: (state) => state.location.pathname });
  const unauthorized = session.error instanceof ApiError && session.error.status === 401;
  const items = [
    {
      id: 'organizations',
      label: t(($) => $.organizations),
      icon: <Building2Icon aria-hidden="true" className="size-4" />,
      link: <Link to="/" />,
      current: path !== '/installation',
    },
    {
      id: 'installation',
      label: t(($) => $.installation),
      icon: <GaugeIcon aria-hidden="true" className="size-4" />,
      link: <Link to="/installation" />,
      current: path === '/installation',
    },
  ];
  return (
    <AppShell
      brand={
        <Link to="/" className="brand">
          {t(($) => $.brand)}
        </Link>
      }
      portalNavigation={
        session.data && <PortalNavigationMenu title={t(($) => $.portal)} items={items} />
      }
      account={
        session.data && (
          <PortalAccountMenu name={session.data.name} csrfToken={session.data.csrfToken} />
        )
      }
    >
      {session.isPending ? (
        <p role="status">{t(($) => $.loading)}</p>
      ) : unauthorized ? (
        <div className="space-y-5">
          <h1>{t(($) => $.portal)}</h1>
          <Button nativeButton={false} render={<a href="/auth/login" />}>
            {t(($) => $.signIn)}
          </Button>
        </div>
      ) : session.error ? (
        <div className="space-y-4">
          <p>{t(($) => $.forbidden)}</p>
          <ErrorMessage error={session.error} />
        </div>
      ) : (
        <Outlet />
      )}
    </AppShell>
  );
}

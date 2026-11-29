import { LogInIcon, RefreshCwIcon } from 'lucide-react';
import { workforceNavigation } from './navigation';
import { Link, Outlet, useRouter, useRouterState } from '@tanstack/react-router';
import { AppShell } from '@umbrine/app-shell';
import { PortalAccountMenu } from '@umbrine/app-shell/account-menu';
import { PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { ApiError } from '@umbrine/api-client';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useTranslation } from '@umbrine/i18n';
import { useStaffSession } from '@umbrine/auth/staff';

export function WorkforceShell() {
  const { t } = useTranslation('operator');
  const { t: common } = useTranslation('common');
  const router = useRouter();
  const session = useStaffSession();
  const path = useRouterState({ select: (state) => state.location.pathname });
  const unauthorized = session.error instanceof ApiError && session.error.status === 401;
  return (
    <AppShell
      brand={
        <Link to="/" className="brand">
          {t(($) => $.brand)}
        </Link>
      }
      portalNavigation={
        session.data && (
          <PortalNavigationMenu title={t(($) => $.portal)} items={workforceNavigation(path, t)} />
        )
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
            <LogInIcon aria-hidden="true" />
            {t(($) => $.signIn)}
          </Button>
        </div>
      ) : session.error ? (
        <div className="space-y-4">
          <p>{t(($) => $.forbidden)}</p>
          <ErrorMessage error={session.error} />
          <Button
            disabled={session.isFetching}
            onClick={async () => {
              const result = await session.refetch();
              if (result.isSuccess) await router.invalidate();
            }}
          >
            <RefreshCwIcon aria-hidden="true" />
            {common(($) => $['customerShell.tryAgain'])}
          </Button>
        </div>
      ) : (
        <Outlet key={session.data!.id} />
      )}
    </AppShell>
  );
}

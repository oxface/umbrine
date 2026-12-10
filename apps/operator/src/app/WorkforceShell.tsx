import { Activity, useState } from 'react';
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
import { useSessionLifecycle, useStaffSession } from '@umbrine/auth/staff';

export function WorkforceShell() {
  const { t } = useTranslation('operator');
  const { t: common } = useTranslation('common');
  const router = useRouter();
  const session = useStaffSession();
  const lifecycle = useSessionLifecycle();
  const path = useRouterState({ select: (state) => state.location.pathname });
  const unauthorized = session.error instanceof ApiError && session.error.status === 401;
  const refused =
    session.error instanceof ApiError &&
    session.error.status >= 400 &&
    session.error.status < 500 &&
    session.error.status !== 408 &&
    session.error.status !== 429;
  const [rejected, setRejected] = useState(false);
  if (refused && !rejected) setRejected(true);
  else if (session.isSuccess && rejected) setRejected(false);
  // A transient retry cannot revive a session that was explicitly refused.
  const account = !refused && !rejected && session.data;
  return (
    <AppShell
      brand={
        <Link to="/" className="brand">
          {t(($) => $.brand)}
        </Link>
      }
      portalNavigation={
        account && (
          <PortalNavigationMenu title={t(($) => $.portal)} items={workforceNavigation(path, t)} />
        )
      }
      account={
        account && (
          <PortalAccountMenu
            name={account.name}
            csrfToken={account.csrfToken}
            onSignOut={lifecycle.announceSignOut}
          />
        )
      }
    >
      {session.isPending ? <p role="status">{t(($) => $.loading)}</p> : null}
      {account && lifecycle.held ? (
        <p role="status">{common(($) => $['customerShell.confirmingSession'])}</p>
      ) : null}
      {unauthorized ? (
        <div className="space-y-5">
          <h1>{t(($) => $.portal)}</h1>
          <Button nativeButton={false} render={<a href="/auth/login" />}>
            <LogInIcon aria-hidden="true" />
            {t(($) => $.signIn)}
          </Button>
        </div>
      ) : session.error ? (
        <div className="space-y-4">
          {!account && <p>{t(($) => $.forbidden)}</p>}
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
      ) : null}
      {/* A resumed document keeps unsaved work mounted but hidden until the session is confirmed. */}
      {account && (
        <Activity mode={lifecycle.held ? 'hidden' : 'visible'}>
          <Outlet key={account.id} />
        </Activity>
      )}
    </AppShell>
  );
}

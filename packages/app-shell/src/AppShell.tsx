import { PortalActivityIndicator } from './portal-activity';
import { useRouterState } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import type { ReactNode } from 'react';
import './style.css';
import { ThemeSwitcher } from './ThemeSwitcher';
import type { ContentLayout } from './content-layout';
import { TooltipProvider } from '@umbrine/ui/components/tooltip';
import { ContextHelp } from './help';
import { useInitialQueryCount, usePortalOpening } from './portal-readiness';

export function AppShell({
  brand,
  account,
  navigation,
  organizationNavigation,
  portalNavigation,
  footer,
  activity = <PortalActivityIndicator />,
  children,
  contentLayout = 'standard',
  initialSessionPending,
}: {
  brand: ReactNode;
  account?: ReactNode;
  navigation?: ReactNode;
  organizationNavigation?: ReactNode;
  portalNavigation?: ReactNode;
  footer?: ReactNode;
  activity?: ReactNode;
  children: ReactNode;
  contentLayout?: ContentLayout;
  initialSessionPending?: boolean;
}) {
  const { t } = useTranslation('common');
  const initialQueries = useInitialQueryCount();
  const route = useRouterState({
    select: (state) => ({
      busy: state.isLoading || state.status === 'pending',
      resolved: state.resolvedLocation
        ? state.resolvedLocation.pathname + state.resolvedLocation.searchStr
        : undefined,
    }),
  });

  const screenBusy = route.busy || initialQueries > 0;
  const opening = usePortalOpening(
    initialSessionPending !== undefined,
    screenBusy || initialSessionPending === true,
  );

  return (
    <TooltipProvider>
      <div
        className="app-shell"
        data-layout={contentLayout}
        data-portal-opening={opening ? '' : undefined}
        inert={opening}
      >
        <header className="topbar">
          <div
            data-testid="topbar-primary"
            className="topbar__primary flex min-w-0 flex-wrap items-center gap-1 sm:gap-5"
          >
            {portalNavigation}
            {brand}
            {navigation && (
              <nav aria-label={t(($) => $['appShell.applications'])}>{navigation}</nav>
            )}
          </div>
          {organizationNavigation && (
            <nav className="topbar__organization" aria-label={t(($) => $['appShell.organization'])}>
              {organizationNavigation}
            </nav>
          )}
          <div data-testid="topbar-account" className="account flex items-center gap-1 sm:gap-3">
            {activity}
            <ContextHelp />
            <ThemeSwitcher />
            {account}
          </div>
        </header>
        <main
          className="app-shell__content"
          data-layout={contentLayout}
          data-route={route.resolved}
          data-route-state={route.busy ? 'pending' : 'settled'}
          data-pending-queries={initialQueries}
          aria-busy={screenBusy}
        >
          {children}
        </main>
        {footer && <footer>{footer}</footer>}
      </div>
    </TooltipProvider>
  );
}

import { PortalActivityIndicator } from './portal-activity';
import { useTranslation } from '@umbrine/i18n';
import type { ReactNode } from 'react';
import './style.css';
import { ThemeSwitcher } from './ThemeSwitcher';
import type { ContentLayout } from './content-layout';
import { TooltipProvider } from '@umbrine/ui/components/tooltip';
import { ContextHelp } from './help';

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
}) {
  const { t } = useTranslation('common');

  return (
    <TooltipProvider>
      <div className="app-shell" data-layout={contentLayout}>
        <header className="topbar">
          <div
            data-testid="topbar-primary"
            className="topbar__primary flex min-w-0 items-center gap-2 sm:gap-5"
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
          <div data-testid="topbar-account" className="account flex items-center gap-3">
            {activity}
            <ContextHelp />
            <ThemeSwitcher />
            {account}
          </div>
        </header>
        <main className="app-shell__content" data-layout={contentLayout}>
          {children}
        </main>
        {footer && <footer>{footer}</footer>}
      </div>
    </TooltipProvider>
  );
}

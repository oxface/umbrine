import { PortalActivityIndicator } from './portal-activity';
import { useTranslation } from '@umbrine/i18n';
import type { ReactNode } from 'react';
import './style.css';
import { ThemeSwitcher } from './ThemeSwitcher';

export function AppShell({
  brand,
  account,
  navigation,
  organizationNavigation,
  portalNavigation,
  footer,
  children,
}: {
  brand: ReactNode;
  account?: ReactNode;
  navigation?: ReactNode;
  organizationNavigation?: ReactNode;
  portalNavigation?: ReactNode;
  footer?: ReactNode;
  children: ReactNode;
}) {
  const { t } = useTranslation('common');

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="topbar__primary flex min-w-0 items-center gap-2 sm:gap-5">
          {portalNavigation}
          {brand}
          {navigation && <nav aria-label={t(($) => $['appShell.applications'])}>{navigation}</nav>}
        </div>
        {organizationNavigation && (
          <nav className="topbar__organization" aria-label={t(($) => $['appShell.organization'])}>
            {organizationNavigation}
          </nav>
        )}
        <div className="account flex items-center gap-3">
          <PortalActivityIndicator />
          <ThemeSwitcher />
          {account}
        </div>
      </header>
      <main className="app-shell__content">{children}</main>
      {footer && <footer>{footer}</footer>}
    </div>
  );
}

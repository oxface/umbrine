import { useTranslation } from '@umbrine/i18n';
import type { ReactNode } from 'react';
import './style.css';

export function AppShell({
  brand,
  account,
  navigation,
  organizationNavigation,
  footer,
  children,
}: {
  brand: ReactNode;
  account?: ReactNode;
  navigation?: ReactNode;
  organizationNavigation?: ReactNode;
  footer?: ReactNode;
  children: ReactNode;
}) {
  const { t } = useTranslation('common');

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="topbar__primary flex min-w-0 items-center gap-2 sm:gap-5">
          {brand}
          {navigation && <nav aria-label={t(($) => $['appShell.applications'])}>{navigation}</nav>}
        </div>
        {organizationNavigation && (
          <nav className="topbar__organization" aria-label={t(($) => $['appShell.organization'])}>
            {organizationNavigation}
          </nav>
        )}
        <div className="account">{account}</div>
      </header>
      <main className="app-shell__content">{children}</main>
      {footer && <footer>{footer}</footer>}
    </div>
  );
}

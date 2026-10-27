import type { ReactNode } from 'react';
import './style.css';

export function AppShell({
  brand,
  account,
  footer,
  children,
}: {
  brand: ReactNode;
  account?: ReactNode;
  footer?: ReactNode;
  children: ReactNode;
}) {
  return (
    <div className="app-shell">
      <header className="topbar">
        {brand}
        <div className="account">{account}</div>
      </header>
      <main className="app-shell__content">{children}</main>
      {footer && <footer>{footer}</footer>}
    </div>
  );
}

import { Link, Outlet, useLocation } from '@tanstack/react-router';
import { CustomerShell } from '@umbrine/app-shell/customer';

export function ApplicationShell() {
  const location = useLocation();
  return (
    <CustomerShell
      returnUrl={location.href}
      brand={
        <Link to="/" className="brand">
          <span className="brand-mark">u</span>umbrine
        </Link>
      }
    >
      <Outlet />
    </CustomerShell>
  );
}

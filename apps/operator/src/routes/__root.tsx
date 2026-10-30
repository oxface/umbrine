import type { SessionRouterContext } from '@umbrine/auth/router';
import { createRootRouteWithContext } from '@tanstack/react-router';
import { PortalRouteError } from '@umbrine/app-shell/route-error';
import { PortalNavigationGuard } from '@umbrine/app-shell/navigation';
import { WorkforceShell } from '@/app/WorkforceShell';

export const Route = createRootRouteWithContext<SessionRouterContext>()({
  errorComponent: PortalRouteError,
  component: () => (
    <PortalNavigationGuard>
      <WorkforceShell />
    </PortalNavigationGuard>
  ),
});

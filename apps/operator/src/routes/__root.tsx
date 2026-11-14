import type { SessionRouterContext } from '@umbrine/auth/router';
import { createRootRouteWithContext } from '@tanstack/react-router';
import { PortalRouteError } from '@umbrine/app-shell/route-error';
import { PortalNavigationGuard } from '@umbrine/app-shell/navigation';
import { WorkforceShell } from '@/app/WorkforceShell';
import { HelpProvider } from '@umbrine/app-shell/help';

export const Route = createRootRouteWithContext<SessionRouterContext>()({
  errorComponent: PortalRouteError,
  component: () => (
    <HelpProvider environment={{ VITE_HELP_ORIGIN: import.meta.env.VITE_HELP_ORIGIN }}>
      <PortalNavigationGuard>
        <WorkforceShell />
      </PortalNavigationGuard>
    </HelpProvider>
  ),
});

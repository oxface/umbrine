import type { SessionRouterContext } from '@umbrine/auth/router';
import { createRootRouteWithContext } from '@tanstack/react-router';
import { PortalRouteError } from '@umbrine/app-shell/route-error';
import { ApplicationShell } from '@/app/ApplicationShell';

export const Route = createRootRouteWithContext<SessionRouterContext>()({
  errorComponent: PortalRouteError,
  component: ApplicationShell,
});

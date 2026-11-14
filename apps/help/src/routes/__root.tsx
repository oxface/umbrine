import { createRootRoute } from '@tanstack/react-router';
import { PortalRouteError } from '@umbrine/app-shell/route-error';
import { HelpShell } from '@/app/HelpShell';
import { HelpNotFound } from '@/features/help/HelpNotFound';

export const Route = createRootRoute({
  component: HelpShell,
  errorComponent: PortalRouteError,
  notFoundComponent: HelpNotFound,
});

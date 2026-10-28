import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { PortalRouteError } from '@umbrine/app-shell/route-error';
import { PortalNavigationGuard } from '@umbrine/app-shell/navigation';
import { ApplicationShell } from './layout/ApplicationShell';
import { OrganizationsView } from './views/OrganizationsView';
import { OrganizationView } from './views/OrganizationView';
import { InvitationView } from './views/InvitationView';

const rootRoute = createRootRoute({
  errorComponent: PortalRouteError,
  component: () => (
    <PortalNavigationGuard>
      <ApplicationShell />
    </PortalNavigationGuard>
  ),
});
const indexRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: OrganizationsView,
  validateSearch: (search: Record<string, unknown>): { manage?: boolean } => ({
    manage: search.manage === true || search.manage === 'true' ? true : undefined,
  }),
});
const organizationRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/organizations/$organizationSlug',
  component: OrganizationView,
});
const invitationRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/invitations/$invitationToken',
  component: InvitationView,
});
export const router = createRouter({
  routeTree: rootRoute.addChildren([indexRoute, organizationRoute, invitationRoute]),
});
declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}

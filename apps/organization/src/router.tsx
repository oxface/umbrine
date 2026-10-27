import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { ApplicationShell } from './layout/ApplicationShell';
import { OrganizationsView } from './views/OrganizationsView';
import { OrganizationView } from './views/OrganizationView';

const rootRoute = createRootRoute({ component: ApplicationShell });
const indexRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: OrganizationsView,
});
const organizationRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/organizations/$organizationSlug',
  component: OrganizationView,
});
export const router = createRouter({
  routeTree: rootRoute.addChildren([indexRoute, organizationRoute]),
});
declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}

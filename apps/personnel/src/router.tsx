import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { PortalRouteError } from '@umbrine/app-shell/route-error';
import { PortalNavigationGuard } from '@umbrine/app-shell/navigation';
import { ApplicationShell } from './layout/ApplicationShell';
import { OrganizationsView } from './views/OrganizationsView';
import { PeopleView } from './views/PeopleView';
import { PersonView } from './views/PersonView';
const root = createRootRoute({
  errorComponent: PortalRouteError,
  component: () => (
    <PortalNavigationGuard>
      <ApplicationShell />
    </PortalNavigationGuard>
  ),
});
const index = createRoute({
  getParentRoute: () => root,
  path: '/',
  component: OrganizationsView,
  validateSearch: (search: Record<string, unknown>): { manage?: boolean } => ({
    manage: search.manage === true || search.manage === 'true' ? true : undefined,
  }),
});
const people = createRoute({
  getParentRoute: () => root,
  path: '/organizations/$organizationSlug/people',
  component: PeopleView,
});
const person = createRoute({
  getParentRoute: () => root,
  path: '/organizations/$organizationSlug/people/$personSlug',
  component: PersonView,
});
export const router = createRouter({ routeTree: root.addChildren([index, people, person]) });
declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}

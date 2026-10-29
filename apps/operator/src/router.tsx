import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { PortalRouteError } from '@umbrine/app-shell/route-error';
import { PortalNavigationGuard } from '@umbrine/app-shell/navigation';
import { WorkforceShell } from './layout/WorkforceShell';
import { OrganizationsView } from './views/OrganizationsView';
import { AllowanceView } from './views/AllowanceView';
const root = createRootRoute({
  errorComponent: PortalRouteError,
  component: () => (
    <PortalNavigationGuard>
      <WorkforceShell />
    </PortalNavigationGuard>
  ),
});
const index = createRoute({ getParentRoute: () => root, path: '/', component: OrganizationsView });
const installation = createRoute({
  getParentRoute: () => root,
  path: '/installation',
  component: () => <AllowanceView />,
});
const organization = createRoute({
  getParentRoute: () => root,
  path: '/organizations/$slug',
  component: () => {
    const { slug } = organization.useParams();
    return <AllowanceView key={slug} slug={slug} />;
  },
});
export const router = createRouter({
  routeTree: root.addChildren([index, installation, organization]),
});
declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}

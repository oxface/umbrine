import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { PortalRouteError } from '@umbrine/app-shell/route-error';
import { PortalNavigationGuard } from '@umbrine/app-shell/navigation';
import { ApplicationShell } from './layout/ApplicationShell';
import { HiringLandingView } from './views/HiringLandingView';
import { CriteriaView } from './views/CriteriaView';
import { CriterionView } from './views/CriterionView';
import { CriterionDefaultsView } from './views/CriterionDefaultsView';
import { CriterionRevisionView } from './views/CriterionRevisionView';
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
  component: HiringLandingView,
});
const criteria = createRoute({
  getParentRoute: () => root,
  path: '/organizations/$organizationSlug/criteria',
  component: CriteriaView,
});
const criterion = createRoute({
  getParentRoute: () => root,
  path: '/organizations/$organizationSlug/criteria/$criterionSlug',
  component: CriterionView,
});
const revision = createRoute({
  getParentRoute: () => root,
  path: '/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber',
  component: CriterionRevisionView,
});
const defaults = createRoute({
  getParentRoute: () => root,
  path: '/organizations/$organizationSlug/settings/criteria',
  component: CriterionDefaultsView,
});
export const router = createRouter({
  routeTree: root.addChildren([index, criteria, criterion, revision, defaults]),
});
declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}

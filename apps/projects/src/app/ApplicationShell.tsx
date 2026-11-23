import { getRouteApi } from '@tanstack/react-router';
import { createPortalShell } from '@umbrine/app-shell/portal';
import { loadOrganizations } from './organizations';
import { ProjectsNavigation } from './ProjectsNavigation';

const accounts = getRouteApi('/_authenticated/organizations/$organizationSlug_/customer-accounts/');
const account = getRouteApi(
  '/_authenticated/organizations/$organizationSlug_/customer-accounts/$customerAccountId',
);

const reviews = getRouteApi('/_authenticated/organizations/$organizationSlug_/reviews');

export const ApplicationShell = createPortalShell({
  application: 'projects',
  environment: import.meta.env,
  loadOrganizations,
  navigation: ProjectsNavigation,
  organizationDestination: ({ organizationSlug, routeId }) => {
    const section =
      routeId === reviews.id
        ? 'reviews'
        : routeId === accounts.id || routeId === account.id
          ? 'customer-accounts'
          : 'projects';
    return `/organizations/${encodeURIComponent(organizationSlug)}/${section}`;
  },
});

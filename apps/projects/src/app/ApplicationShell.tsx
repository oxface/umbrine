import { getRouteApi } from '@tanstack/react-router';
import { createPortalShell } from '@umbrine/app-shell/portal';
import { loadOrganizations } from './organizations';
import { ProjectsNavigation } from './ProjectsNavigation';

const accounts = getRouteApi('/_authenticated/organizations/$organizationSlug_/customer-accounts/');
const account = getRouteApi(
  '/_authenticated/organizations/$organizationSlug_/customer-accounts/$customerAccountId',
);

const reviews = getRouteApi('/_authenticated/organizations/$organizationSlug_/reviews');

const teams = getRouteApi('/_authenticated/organizations/$organizationSlug_/teams/');
const team = getRouteApi('/_authenticated/organizations/$organizationSlug_/teams/$teamId');

const expertRequests = getRouteApi(
  '/_authenticated/organizations/$organizationSlug_/expert-requests/',
);
const newExpertRequest = getRouteApi(
  '/_authenticated/organizations/$organizationSlug_/expert-requests/new',
);
const expertRequest = getRouteApi(
  '/_authenticated/organizations/$organizationSlug_/expert-requests/$requestId',
);

const assignmentRequests = getRouteApi(
  '/_authenticated/organizations/$organizationSlug_/assignment-requests',
);

const sections = new Map<string, string>([
  [accounts.id, 'customer-accounts'],
  [account.id, 'customer-accounts'],
  [reviews.id, 'reviews'],
  [assignmentRequests.id, 'assignment-requests'],
  [expertRequests.id, 'expert-requests'],
  [newExpertRequest.id, 'expert-requests'],
  [expertRequest.id, 'expert-requests'],
  [teams.id, 'teams'],
  [team.id, 'teams'],
]);

export const ApplicationShell = createPortalShell({
  application: 'projects',
  environment: import.meta.env,
  loadOrganizations,
  navigation: ProjectsNavigation,
  organizationDestination: ({ organizationSlug, routeId }) => {
    const section = (routeId && sections.get(routeId)) || 'projects';
    return `/organizations/${encodeURIComponent(organizationSlug)}/${section}`;
  },
});

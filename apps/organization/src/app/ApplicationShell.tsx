import { createPortalShell } from '@umbrine/app-shell/portal';
import { api } from '../features/organizations/api';
import { OrganizationHandbookNavigation } from './OrganizationHandbookNavigation';

export const ApplicationShell = createPortalShell({
  application: 'organization',
  environment: import.meta.env,
  loadOrganizations: api.organizations,
  navigation: OrganizationHandbookNavigation,
});

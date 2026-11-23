import { createPortalShell } from '@umbrine/app-shell/portal';
import { api } from '../features/organizations/api';
import { OrganizationNavigation } from './OrganizationNavigation';

export const ApplicationShell = createPortalShell({
  application: 'organization',
  environment: import.meta.env,
  loadOrganizations: api.organizations,
  navigation: OrganizationNavigation,
});

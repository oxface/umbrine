import { createPortalShell } from '@umbrine/app-shell/portal';
import { accessApi } from '@/shared/access/api';
import { HiringNavigation } from './HiringNavigation';
import { hiringOrganizationDestination } from './navigation';

export const ApplicationShell = createPortalShell({
  application: 'hiring',
  environment: import.meta.env,
  loadOrganizations: accessApi.organizations,
  navigation: HiringNavigation,
  organizationDestination: ({ organizationSlug, currentOrganizationSlug, pathname }) =>
    hiringOrganizationDestination(pathname, currentOrganizationSlug).replace(
      '$organizationSlug',
      encodeURIComponent(organizationSlug),
    ),
});

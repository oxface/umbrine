import { isPortalNavigationPath } from '@umbrine/app-shell/portal-menu';
import { createPortalShell } from '@umbrine/app-shell/portal';
import { loadOrganizations } from './organizations';
import { EmployeeNavigation } from './EmployeeNavigation';

export const ApplicationShell = createPortalShell({
  application: 'employee',
  environment: import.meta.env,
  loadOrganizations,
  navigation: EmployeeNavigation,
  organizationDestination: ({ organizationSlug, currentOrganizationSlug, pathname }) =>
    currentOrganizationSlug &&
    isPortalNavigationPath(
      pathname,
      `/organizations/${encodeURIComponent(currentOrganizationSlug)}/handbook`,
    )
      ? `/organizations/${encodeURIComponent(organizationSlug)}/handbook`
      : `/organizations/${encodeURIComponent(organizationSlug)}/inbox`,
});

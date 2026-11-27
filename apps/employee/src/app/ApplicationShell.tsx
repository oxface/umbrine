import { isPortalNavigationPath } from '@umbrine/app-shell/portal-menu';
import { createPortalShell } from '@umbrine/app-shell/portal';
import { loadOrganizations } from './organizations';
import { EmployeeNavigation } from './EmployeeNavigation';

export const ApplicationShell = createPortalShell({
  application: 'employee',
  environment: import.meta.env,
  loadOrganizations,
  navigation: EmployeeNavigation,
  organizationDestination: ({ organizationSlug, currentOrganizationSlug, pathname }) => {
    const current = `/organizations/${encodeURIComponent(currentOrganizationSlug ?? '')}`;
    const section = ['handbook', 'leave', 'time-reporting', 'performance-reviews'].find(
      (candidate) =>
        currentOrganizationSlug && isPortalNavigationPath(pathname, `${current}/${candidate}`),
    );

    return `/organizations/${encodeURIComponent(organizationSlug)}/${section ?? 'inbox'}`;
  },
});

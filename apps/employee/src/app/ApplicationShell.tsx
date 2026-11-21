import { createPortalShell } from '@umbrine/app-shell/portal';
import { loadOrganizations } from './organizations';

export const ApplicationShell = createPortalShell({
  application: 'employee',
  environment: import.meta.env,
  loadOrganizations,
});

import { createPortalShell } from '@umbrine/app-shell/portal';
import { api } from '../features/people/api';

export const ApplicationShell = createPortalShell({
  application: 'personnel',
  environment: import.meta.env,
  loadOrganizations: api.organizations,
});

import { createPortalShell } from '@umbrine/app-shell/portal';
import { api } from '../features/framework/api';
import { GrowthNavigation } from './GrowthNavigation';

export const ApplicationShell = createPortalShell({
  application: 'growth',
  environment: import.meta.env,
  loadOrganizations: api.organizations,
  navigation: GrowthNavigation,
});

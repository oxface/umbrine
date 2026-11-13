import { createPortalShell } from '@umbrine/app-shell/portal';
import { accessApi } from '@/shared/access/api';
import { GrowthNavigation } from './GrowthNavigation';

export const ApplicationShell = createPortalShell({
  application: 'growth',
  environment: import.meta.env,
  loadOrganizations: accessApi.organizations,
  navigation: GrowthNavigation,
});

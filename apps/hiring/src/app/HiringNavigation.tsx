import { useLocation } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { hiringNavigation } from './navigation';

export function HiringNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const location = useLocation();
  return (
    <PortalNavigationMenu
      title={t(($) => $.hiring)}
      items={hiringNavigation(organizationSlug, location.pathname, t)}
    />
  );
}

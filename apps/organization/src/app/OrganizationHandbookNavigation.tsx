import { Link, useLocation } from '@tanstack/react-router';
import { BookOpenIcon, SettingsIcon } from 'lucide-react';
import { isPortalNavigationPath, PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { useTranslation } from '@umbrine/i18n';
import { useHandbookNavigationAccess } from '../features/handbook/useHandbookAuthoring';

export function OrganizationHandbookNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('handbook');
  const { pathname } = useLocation();
  const canAuthor = useHandbookNavigationAccess(organizationSlug);
  if (!canAuthor) return null;

  const base = `/organizations/${encodeURIComponent(organizationSlug)}`;
  return (
    <PortalNavigationMenu
      title={t(($) => $.organizationPortal)}
      items={[
        {
          id: 'settings',
          label: t(($) => $.organizationSettings),
          icon: <SettingsIcon aria-hidden="true" className="size-4" />,
          link: <Link to="/organizations/$organizationSlug" params={{ organizationSlug }} />,
          current: pathname === base,
        },
        {
          id: 'handbook',
          label: t(($) => $.authoring),
          icon: <BookOpenIcon aria-hidden="true" className="size-4" />,
          link: (
            <Link
              to="/organizations/$organizationSlug/handbook/pages"
              params={{ organizationSlug }}
            />
          ),
          current: isPortalNavigationPath(pathname, `${base}/handbook`),
        },
      ]}
    />
  );
}

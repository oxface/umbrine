import { Link, useMatchRoute } from '@tanstack/react-router';
import { BookOpenIcon, SettingsIcon } from 'lucide-react';
import { PortalNavigationMenu, type PortalNavigationItem } from '@umbrine/app-shell/portal-menu';
import { useTranslation } from '@umbrine/i18n';
import { useOrganizationPermissions } from '../features/organizations/useOrganizationPermissions';

export function OrganizationNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('handbook');
  const matchRoute = useMatchRoute();
  const permissions = useOrganizationPermissions(organizationSlug);
  const canAuthor = permissions.some(
    (permission) =>
      permission === 'handbook.pages.manage-drafts' || permission === 'handbook.pages.publish',
  );
  if (!canAuthor) return null;

  const params = { organizationSlug };
  const items: PortalNavigationItem[] = [
    {
      id: 'settings',
      label: t(($) => $.organizationSettings),
      icon: <SettingsIcon aria-hidden="true" className="size-4" />,
      link: (
        <Link
          to="/organizations/$organizationSlug"
          params={params}
          activeOptions={{ exact: true }}
        />
      ),
      current: !!matchRoute({ to: '/organizations/$organizationSlug', params }),
    },
  ];
  items.push({
    id: 'handbook',
    label: t(($) => $.authoring),
    icon: <BookOpenIcon aria-hidden="true" className="size-4" />,
    link: <Link to="/organizations/$organizationSlug/handbook/pages" params={params} />,
    current: !!matchRoute({
      to: '/organizations/$organizationSlug/handbook/pages',
      params,
      fuzzy: true,
    }),
  });

  return <PortalNavigationMenu title={t(($) => $.organizationPortal)} items={items} />;
}

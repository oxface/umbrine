import { Link, useLocation } from '@tanstack/react-router';
import { BookOpenIcon, InboxIcon } from 'lucide-react';
import { isPortalNavigationPath, PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { useTranslation } from '@umbrine/i18n';

const destinations = [
  { id: 'inbox', label: 'inbox', icon: InboxIcon, to: '/organizations/$organizationSlug/inbox' },
  {
    id: 'handbook',
    label: 'handbook.title',
    icon: BookOpenIcon,
    to: '/organizations/$organizationSlug/handbook',
  },
] as const;

export function EmployeeNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');
  const { pathname } = useLocation();
  return (
    <PortalNavigationMenu
      title={t(($) => $.employee)}
      items={destinations.map(({ id, label, to, icon: Icon }) => ({
        id,
        label: t(($) => $[label]),
        icon: <Icon aria-hidden="true" className="size-4" />,
        link: <Link to={to} params={{ organizationSlug }} />,
        current: isPortalNavigationPath(
          pathname,
          to.replace('$organizationSlug', encodeURIComponent(organizationSlug)),
        ),
      }))}
    />
  );
}

import { Link, useLocation } from '@tanstack/react-router';
import { ClipboardCheckIcon, UsersIcon } from 'lucide-react';
import { isPortalNavigationPath, PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { useTranslation } from '@umbrine/i18n';

const destinations = [
  {
    id: 'people',
    to: '/organizations/$organizationSlug/people',
    label: 'peopleView.people',
    icon: UsersIcon,
  },
  {
    id: 'probation',
    to: '/organizations/$organizationSlug/probation',
    label: 'probation.title',
    icon: ClipboardCheckIcon,
  },
] as const;

export function PersonnelNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('personnel');
  const { pathname } = useLocation();
  return (
    <PortalNavigationMenu
      title={t(($) => $['peopleView.personnel'])}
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

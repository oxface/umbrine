import { Link } from '@tanstack/react-router';
import { Building2Icon, GaugeIcon } from 'lucide-react';
import type { TFunction } from '@umbrine/i18n';
import { isPortalNavigationPath, type PortalNavigationItem } from '@umbrine/app-shell/portal-menu';

export const navigationDefinitions = [
  {
    id: 'organizations',
    labelKey: 'organizations',
    icon: Building2Icon,
    to: '/',
    activePaths: ['/', '/organizations'],
  },
  {
    id: 'installation',
    labelKey: 'installation',
    icon: GaugeIcon,
    to: '/installation',
    activePaths: ['/installation'],
  },
] as const;

export function workforceNavigation(
  pathname: string,
  t: TFunction<'operator'>,
): PortalNavigationItem[] {
  return navigationDefinitions.map((definition) => ({
    id: definition.id,
    label: t(($) => $[definition.labelKey]),
    icon: <definition.icon aria-hidden="true" className="size-4" />,
    link: <Link to={definition.to} />,
    current: definition.activePaths.some((path) => isPortalNavigationPath(pathname, path)),
  }));
}

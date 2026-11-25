import { Link, useLocation } from '@tanstack/react-router';
import { ClipboardCheckIcon, ListChecksIcon, UsersIcon } from 'lucide-react';
import { isPortalNavigationPath, PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { useTranslation } from '@umbrine/i18n';
import { usePersonnelPermissions } from '../features/people/usePersonnelPermissions';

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
  {
    id: 'onboarding-presets',
    to: '/organizations/$organizationSlug/onboarding/presets',
    label: 'onboarding.presets',
    icon: ListChecksIcon,
  },
] as const;

export function PersonnelNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('personnel');
  const { pathname } = useLocation();
  const { canMaintainOnboardingPresets } = usePersonnelPermissions(organizationSlug);
  return (
    <PortalNavigationMenu
      title={t(($) => $['peopleView.personnel'])}
      items={destinations
        .filter((item) => item.id !== 'onboarding-presets' || canMaintainOnboardingPresets)
        .map(({ id, label, to, icon: Icon }) => ({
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

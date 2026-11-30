import { Link, useLocation } from '@tanstack/react-router';
import {
  BellIcon,
  BookOpenIcon,
  CalendarOffIcon,
  ClockIcon,
  ClipboardListIcon,
  HouseIcon,
  InboxIcon,
  SparklesIcon,
  WrenchIcon,
} from 'lucide-react';
import { isPortalNavigationPath, PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';
import { useTranslation } from '@umbrine/i18n';

const destinations = [
  { id: 'home', icon: HouseIcon, to: '/organizations/$organizationSlug/home' },
  { id: 'inbox', icon: InboxIcon, to: '/organizations/$organizationSlug/inbox' },
  {
    id: 'notifications',
    icon: BellIcon,
    to: '/organizations/$organizationSlug/notifications',
  },
  { id: 'opportunities', icon: SparklesIcon, to: '/organizations/$organizationSlug/opportunities' },
  {
    id: 'technology-experience',
    icon: WrenchIcon,
    to: '/organizations/$organizationSlug/technology-experience',
  },
  {
    id: 'performance-reviews',
    icon: ClipboardListIcon,
    to: '/organizations/$organizationSlug/performance-reviews',
  },
  {
    id: 'handbook',
    icon: BookOpenIcon,
    to: '/organizations/$organizationSlug/handbook',
  },
  {
    id: 'leave',
    icon: CalendarOffIcon,
    to: '/organizations/$organizationSlug/leave',
  },
  {
    id: 'time-reporting',
    icon: ClockIcon,
    to: '/organizations/$organizationSlug/time-reporting',
  },
] as const;

export function EmployeeNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');
  const { t: projects } = useTranslation('projects');
  const { t: leave } = useTranslation('leave');
  const { t: reporting } = useTranslation('timeReporting');
  const { t: reviews } = useTranslation('performanceReviews');
  const { pathname } = useLocation();
  const labels = {
    home: t(($) => $.home),
    inbox: t(($) => $.inbox),
    notifications: t(($) => $.notifications),
    opportunities: projects(($) => $.employeeOpportunities),
    'technology-experience': t(($) => $['technology.title']),
    'performance-reviews': reviews(($) => $.title),
    handbook: t(($) => $['handbook.title']),
    leave: leave(($) => $.title),
    'time-reporting': reporting(($) => $.title),
  };
  return (
    <PortalNavigationMenu
      title={t(($) => $.employee)}
      items={destinations.map((destination) => {
        const { id, to, icon: Icon } = destination;
        return {
          id,
          label: labels[id],
          icon: <Icon aria-hidden="true" className="size-4" />,
          link: <Link to={to} params={{ organizationSlug }} />,
          current: isPortalNavigationPath(
            pathname,
            to.replace('$organizationSlug', encodeURIComponent(organizationSlug)),
          ),
        };
      })}
    />
  );
}

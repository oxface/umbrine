import { Link, useLocation } from '@tanstack/react-router';
import { LayersIcon, ListChecksIcon, TagsIcon, UsersIcon, BookOpenIcon } from 'lucide-react';
import { useQuery } from '@tanstack/react-query';
import { useSession } from '@umbrine/auth';
import { accessApi } from '@/shared/access/api';
import { useTranslation } from '@umbrine/i18n';
import { isPortalNavigationPath, PortalNavigationMenu } from '@umbrine/app-shell/portal-menu';

const destinations = [
  {
    id: 'experience',
    label: 'experience',
    icon: BookOpenIcon,
    to: '/organizations/$organizationSlug/experience',
  },
  {
    id: 'performance-reviews',
    label: 'performanceReviews',
    icon: ListChecksIcon,
    to: '/organizations/$organizationSlug/performance-reviews',
  },
  {
    id: 'reviews',
    label: 'myReviews',
    icon: ListChecksIcon,
    to: '/organizations/$organizationSlug/reviews',
  },
  {
    id: 'shared-roadmaps',
    label: 'sharedRoadmaps',
    icon: BookOpenIcon,
    to: '/organizations/$organizationSlug/shared-roadmaps',
  },
  {
    id: 'mentoring',
    label: 'mentoring',
    icon: UsersIcon,
    to: '/organizations/$organizationSlug/mentoring',
  },
  {
    id: 'roadmap',
    label: 'myRoadmap',
    icon: ListChecksIcon,
    to: '/organizations/$organizationSlug/roadmap',
  },
  {
    id: 'skills',
    label: 'skills',
    icon: ListChecksIcon,
    to: '/organizations/$organizationSlug/skills',
  },
  {
    id: 'profiles',
    label: 'profiles',
    icon: LayersIcon,
    to: '/organizations/$organizationSlug/target-profiles',
  },
  {
    id: 'assessment-history',
    label: 'assessmentHistory',
    icon: LayersIcon,
    to: '/organizations/$organizationSlug/assessment-history',
  },
  {
    id: 'assessor-capabilities',
    label: 'assessorCapabilities',
    icon: ListChecksIcon,
    to: '/organizations/$organizationSlug/assessor-capabilities',
  },
  {
    id: 'baseline-confirmations',
    label: 'baselineConfirmations',
    icon: ListChecksIcon,
    to: '/organizations/$organizationSlug/baseline-confirmations',
  },
  { id: 'tags', label: 'tags', icon: TagsIcon, to: '/organizations/$organizationSlug/tags' },
] as const;

export function GrowthNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('growth');
  const location = useLocation();
  const userId = useSession().data?.user.id;
  const permissions = useQuery({
    queryKey: ['permissions', userId, organizationSlug],
    enabled: !!userId,
    queryFn: () => accessApi.permissions(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const available = destinations.filter(
    ({ id }) =>
      (id !== 'assessor-capabilities' || permissions.data?.includes('growth.roadmap.manage-own')) &&
      (id !== 'baseline-confirmations' ||
        permissions.data?.includes('growth.review.confirm-historical-baseline')),
  );
  return (
    <PortalNavigationMenu
      title={t(($) => $.growth)}
      items={available.map((destination) => ({
        id: destination.id,
        label: t(($) => $[destination.label]),
        icon: <destination.icon aria-hidden="true" className="size-4" />,
        link: <Link to={destination.to} params={{ organizationSlug }} />,
        current: isPortalNavigationPath(
          location.pathname,
          destination.to.replace('$organizationSlug', encodeURIComponent(organizationSlug)),
        ),
      }))}
    />
  );
}

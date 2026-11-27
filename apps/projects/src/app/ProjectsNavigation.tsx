import { Link, useMatchRoute } from '@tanstack/react-router';
import {
  Building2Icon,
  ClipboardCheckIcon,
  ClipboardListIcon,
  FolderOpenIcon,
  UsersIcon,
} from 'lucide-react';
import { PortalNavigationMenu, type PortalNavigationItem } from '@umbrine/app-shell/portal-menu';
import { useTranslation } from '@umbrine/i18n';
import { useReportingMonth } from '@umbrine/time-reporting-work';
import { projectAccess } from '../features/projects/project-access';
import { useProjectPermissions } from '../features/projects/useProjectPermissions';

export function ProjectsNavigation({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const { t: reporting } = useTranslation('timeReporting');
  const matchRoute = useMatchRoute();
  const permissions = useProjectPermissions(organizationSlug);
  const reviewAccess = useReportingMonth(organizationSlug);
  const params = { organizationSlug };
  const items: PortalNavigationItem[] = [];

  if (projectAccess(permissions).canViewCatalogue) {
    items.push(
      {
        id: 'projects',
        label: t(($) => $.heading),
        icon: <FolderOpenIcon aria-hidden="true" className="size-4" />,
        link: <Link to="/organizations/$organizationSlug/projects" params={params} />,
        current: !!matchRoute({
          to: '/organizations/$organizationSlug/projects',
          params,
          fuzzy: true,
        }),
      },
      {
        id: 'teams',
        label: t(($) => $.teams),
        icon: <UsersIcon aria-hidden="true" className="size-4" />,
        link: <Link to="/organizations/$organizationSlug/teams" params={params} />,
        current: !!matchRoute({
          to: '/organizations/$organizationSlug/teams',
          params,
          fuzzy: true,
        }),
      },
      {
        id: 'customer-accounts',
        label: t(($) => $.customerAccounts),
        icon: <Building2Icon aria-hidden="true" className="size-4" />,
        link: <Link to="/organizations/$organizationSlug/customer-accounts" params={params} />,
        current: !!matchRoute({
          to: '/organizations/$organizationSlug/customer-accounts',
          params,
          fuzzy: true,
        }),
      },
    );
  }

  if (projectAccess(permissions).canManageAssignments) {
    items.push({
      id: 'assignment-requests',
      label: t(($) => $.assignmentRequests),
      icon: <ClipboardListIcon aria-hidden="true" className="size-4" />,
      link: <Link to="/organizations/$organizationSlug/assignment-requests" params={params} />,
      current: !!matchRoute({ to: '/organizations/$organizationSlug/assignment-requests', params }),
    });
  }

  if (projectAccess(permissions).canManageExpertRequests) {
    items.push({
      id: 'expert-requests',
      label: t(($) => $.expertRequests),
      icon: <UsersIcon aria-hidden="true" className="size-4" />,
      link: <Link to="/organizations/$organizationSlug/expert-requests" params={params} />,
      current: !!matchRoute({
        to: '/organizations/$organizationSlug/expert-requests',
        params,
        fuzzy: true,
      }),
    });
  }

  if (
    reviewAccess.isSuccess &&
    (reviewAccess.data.isReviewer || reviewAccess.data.isOvertimeApprover)
  ) {
    items.push({
      id: 'reviews',
      label: reporting(($) => $.reviews),
      icon: <ClipboardCheckIcon aria-hidden="true" className="size-4" />,
      link: <Link to="/organizations/$organizationSlug/reviews" params={params} />,
      current: !!matchRoute({ to: '/organizations/$organizationSlug/reviews', params }),
    });
  }

  return items.length > 0 ? (
    <PortalNavigationMenu title={t(($) => $.heading)} items={items} />
  ) : null;
}

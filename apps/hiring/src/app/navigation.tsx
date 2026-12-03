import { Link } from '@tanstack/react-router';
import {
  BriefcaseBusinessIcon,
  MessagesSquareIcon,
  LayersIcon,
  BookOpenIcon,
  ListChecksIcon,
  Settings2Icon,
  UsersIcon,
  UserSearchIcon,
} from 'lucide-react';
import type { TFunction } from '@umbrine/i18n';
import type { hiringPermissions } from '@/shared/access/hiring-permissions';
import { isPortalNavigationPath, type PortalNavigationItem } from '@umbrine/app-shell/portal-menu';

export const navigationDefinitions = [
  {
    id: 'openings',
    labelKey: 'openings.title',
    icon: BriefcaseBusinessIcon,
    to: '/organizations/$organizationSlug/openings',
  },
  {
    id: 'candidates',
    labelKey: 'candidate.title',
    icon: UserSearchIcon,
    to: '/organizations/$organizationSlug/candidates',
    relatedPaths: ['/organizations/$organizationSlug/considerations'],
  },
  {
    id: 'interviews',
    labelKey: 'interviews.title',
    icon: MessagesSquareIcon,
    to: '/organizations/$organizationSlug/interviews',
  },
  {
    id: 'interviewers',
    labelKey: 'registry.title',
    icon: UsersIcon,
    to: '/organizations/$organizationSlug/interviewers',
  },
  {
    id: 'criteria',
    labelKey: 'criteria',
    icon: ListChecksIcon,
    to: '/organizations/$organizationSlug/criteria',
  },
  {
    id: 'opening-types',
    labelKey: 'types.title',
    icon: LayersIcon,
    to: '/organizations/$organizationSlug/opening-types',
  },
  {
    id: 'interview-content',
    labelKey: 'content.title',
    icon: BookOpenIcon,
    to: '/organizations/$organizationSlug/interview-content',
  },
  {
    id: 'defaults',
    labelKey: 'defaults.title',
    icon: Settings2Icon,
    to: '/organizations/$organizationSlug/settings/criteria',
  },
  {
    id: 'interview-methods',
    labelKey: 'methods.title',
    icon: Settings2Icon,
    to: '/organizations/$organizationSlug/settings/interview-methods',
  },
  {
    id: 'interview-assessment-format',
    labelKey: 'assessmentFormat.title',
    icon: Settings2Icon,
    to: '/organizations/$organizationSlug/settings/interview-assessment-format',
  },
] as const;

export function hiringNavigationAccess(
  permissions: ReturnType<typeof hiringPermissions>,
): Record<(typeof navigationDefinitions)[number]['id'], boolean> {
  return {
    criteria: permissions.canViewCriteria,
    candidates: permissions.canViewCandidates,
    openings: permissions.canViewOpenings,
    'opening-types': permissions.canViewTypes,
    'interview-content': permissions.canViewContent,
    interviewers: permissions.canViewInterviewers && permissions.canViewCriteria,
    interviews: true, // Active members can see their own and explicitly shared interviews.
    defaults: permissions.canViewCriteria,
    'interview-methods': permissions.canViewContent,
    'interview-assessment-format': permissions.canConfigureInterviewReportFormat,
  };
}

export function hiringNavigation(
  organizationSlug: string,
  pathname: string,
  t: TFunction<'hiring'>,
  permissions: ReturnType<typeof hiringPermissions>,
): PortalNavigationItem[] {
  const available = hiringNavigationAccess(permissions);
  return navigationDefinitions
    .filter(({ id }) => available[id])
    .map((definition) => ({
      id: definition.id,
      label: t(($) => $[definition.labelKey]),
      icon: <definition.icon aria-hidden="true" className="size-4" />,
      link: <Link to={definition.to} params={{ organizationSlug }} />,
      current: matchesNavigation(definition, organizationSlug, pathname),
    }));
}

export function hiringOrganizationDestination(pathname: string, currentSlug?: string) {
  return (
    navigationDefinitions.find(
      (definition) => currentSlug && matchesNavigation(definition, currentSlug, pathname),
    )?.to ?? '/organizations/$organizationSlug'
  );
}

function matchesNavigation(
  definition: (typeof navigationDefinitions)[number],
  organizationSlug: string,
  pathname: string,
) {
  const paths = [definition.to, ...('relatedPaths' in definition ? definition.relatedPaths : [])];
  return paths.some((path) =>
    isPortalNavigationPath(
      pathname,
      path.replace('$organizationSlug', encodeURIComponent(organizationSlug)),
    ),
  );
}

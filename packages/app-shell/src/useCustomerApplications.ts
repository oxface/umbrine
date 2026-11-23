import { useTranslation } from '@umbrine/i18n';
import {
  Building2Icon,
  InboxIcon,
  UsersIcon,
  BriefcaseBusinessIcon,
  FolderOpenIcon,
  SproutIcon,
  type LucideIcon,
} from 'lucide-react';

// Customer application discovery only. The workforce portal has its own identity boundary.
const customerApplications = [
  {
    id: 'employee',
    labelKey: 'customerApplications.employee',
    icon: InboxIcon,
    originKey: 'VITE_EMPLOYEE_ORIGIN',
    organizationEntry: '/inbox',
  },
  {
    id: 'organization',
    labelKey: 'customerApplications.organization',
    icon: Building2Icon,
    originKey: 'VITE_ORGANIZATION_ORIGIN',
    organizationEntry: '',
  },
  {
    id: 'personnel',
    labelKey: 'customerApplications.personnel',
    icon: UsersIcon,
    originKey: 'VITE_PERSONNEL_ORIGIN',
    organizationEntry: '/people',
  },
  {
    id: 'growth',
    labelKey: 'customerApplications.growth',
    icon: SproutIcon,
    originKey: 'VITE_GROWTH_ORIGIN',
    organizationEntry: '/roadmap',
  },
  {
    id: 'projects',
    labelKey: 'customerApplications.projects',
    icon: FolderOpenIcon,
    originKey: 'VITE_PROJECTS_ORIGIN',
    organizationEntry: '/projects',
  },
  {
    id: 'hiring',
    labelKey: 'customerApplications.hiring',
    icon: BriefcaseBusinessIcon,
    originKey: 'VITE_HIRING_ORIGIN',
    organizationEntry: '/criteria',
  },
] as const;

export type CustomerApplicationId = (typeof customerApplications)[number]['id'];
export type CustomerPortalEnvironment = Readonly<
  Partial<Record<(typeof customerApplications)[number]['originKey'], string>> & {
    VITE_HELP_ORIGIN?: string;
  } & Record<string, unknown>
>;
export type ApplicationMenuItem = {
  id: string;
  name: string;
  href: string;
  icon: LucideIcon;
  current: boolean;
};

export function customerApplicationPath(
  application: CustomerApplicationId,
  organizationSlug?: string,
) {
  const item = customerApplications.find((candidate) => candidate.id === application)!;
  return organizationSlug
    ? `/organizations/${encodeURIComponent(organizationSlug)}${item.organizationEntry}`
    : '/';
}

export function customerApplicationHref(
  application: CustomerApplicationId,
  environment: CustomerPortalEnvironment,
  organizationSlug?: string,
) {
  const item = customerApplications.find((candidate) => candidate.id === application)!;
  return `${(environment[item.originKey] ?? '').replace(/\/+$/, '')}${customerApplicationPath(application, organizationSlug)}`;
}

// Cross-portal entry links are a shell contract; intra-portal routes and actions stay in each app.
export function useCustomerApplications(
  current: CustomerApplicationId,
  environment: CustomerPortalEnvironment,
  organizationSlug?: string,
) {
  const { t } = useTranslation('common');
  const applications: ApplicationMenuItem[] = customerApplications.map((item) => ({
    id: item.id,
    name: t(($) => $[item.labelKey]),
    icon: item.icon,
    href: customerApplicationHref(item.id, environment, organizationSlug),
    current: item.id === current,
  }));
  return { applications, currentApplication: applications.find((item) => item.current)! };
}

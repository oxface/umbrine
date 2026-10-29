import { useTranslation } from '@umbrine/i18n';
import { Building2Icon, UsersIcon, BriefcaseBusinessIcon, type LucideIcon } from 'lucide-react';

// Customer application discovery only. The workforce portal has its own identity boundary.
const customerApplications = [
  { id: 'organization', labelKey: 'customerApplications.organization', icon: Building2Icon },
  { id: 'personnel', labelKey: 'customerApplications.personnel', icon: UsersIcon },
  { id: 'hiring', labelKey: 'customerApplications.hiring', icon: BriefcaseBusinessIcon },
] as const;

export type CustomerApplicationId = (typeof customerApplications)[number]['id'];
export type ApplicationMenuItem = {
  id: string;
  name: string;
  href: string;
  icon: LucideIcon;
  current: boolean;
};

// Applications resolve origins and organization routes; the shell renders the resulting descriptors.
export function useCustomerApplications(
  current: CustomerApplicationId,
  destinations: Record<CustomerApplicationId, string>,
) {
  const { t } = useTranslation('common');
  const applications: ApplicationMenuItem[] = customerApplications.map((item) => ({
    id: item.id,
    name: t(($) => $[item.labelKey]),
    icon: item.icon,
    href: destinations[item.id],
    current: item.id === current,
  }));
  return { applications, currentApplication: applications.find((item) => item.current)! };
}

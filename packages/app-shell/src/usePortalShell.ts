import { useQuery } from '@tanstack/react-query';
import { useLocation, useMatches, useNavigate } from '@tanstack/react-router';
import { useSession } from '@umbrine/auth';
import {
  customerApplicationHref,
  customerApplicationPath,
  useCustomerApplications,
} from './useCustomerApplications';
import type { PortalShellDefinition } from './PortalShell';

export function usePortalShell(definition: PortalShellDefinition) {
  const location = useLocation();
  const navigate = useNavigate();
  const organizationSlug = useMatches({
    select: (matches): string | undefined => {
      const params = matches.at(-1)?.params;
      return params && 'organizationSlug' in params && typeof params.organizationSlug === 'string'
        ? params.organizationSlug
        : undefined;
    },
  });
  const session = useSession();
  const organizations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['organizations', session.data?.user.id],
    queryFn: definition.loadOrganizations,
    enabled: session.isSuccess,
  });
  const { applications, currentApplication } = useCustomerApplications(
    definition.application,
    definition.environment,
    organizationSlug,
  );

  return {
    returnUrl: location.href,
    organizationSlug,
    organizations,
    applications,
    applicationName: currentApplication.name,
    selectOrganization: (nextSlug: string) => {
      const href =
        definition.organizationDestination?.({
          organizationSlug: nextSlug,
          currentOrganizationSlug: organizationSlug,
          pathname: location.pathname,
        }) ?? customerApplicationPath(definition.application, nextSlug);
      void navigate({ href });
    },
    manageOrganizations: () => {
      const href = customerApplicationHref('organization', definition.environment) + '?manage=true';
      void navigate({ href, reloadDocument: true });
    },
  };
}

import type { ComponentProps, ComponentType } from 'react';
import { Link, Outlet } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { CustomerShell } from './CustomerShell';
import { OrganizationSwitcher } from './OrganizationSwitcher';
import type { CustomerApplicationId, CustomerPortalEnvironment } from './useCustomerApplications';
import { usePortalShell } from './usePortalShell';
import { PortalNavigationGuard } from './PortalNavigationGuard';
import { HelpProvider } from './help';

export type PortalShellDefinition = {
  application: CustomerApplicationId;
  environment: CustomerPortalEnvironment;
  loadOrganizations: () => Promise<ComponentProps<typeof OrganizationSwitcher>['organizations']>;
  navigation?: ComponentType<{ organizationSlug: string }>;
  organizationDestination?: (context: {
    organizationSlug: string;
    currentOrganizationSlug?: string;
    pathname: string;
    routeId?: string;
  }) => string;
};

export function createPortalShell(definition: PortalShellDefinition) {
  return function PortalShell() {
    return (
      <HelpProvider environment={definition.environment}>
        <PortalNavigationGuard>
          <PortalShellContent definition={definition} />
        </PortalNavigationGuard>
      </HelpProvider>
    );
  };
}

function PortalShellContent({ definition }: { definition: PortalShellDefinition }) {
  const { t } = useTranslation('common');
  const portal = usePortalShell(definition);
  const Navigation = definition.navigation;

  return (
    <CustomerShell
      returnUrl={portal.returnUrl}
      application={portal.applicationName}
      applications={portal.applications}
      portalNavigation={
        portal.organizationSlug && Navigation ? (
          <Navigation organizationSlug={portal.organizationSlug} />
        ) : undefined
      }
      organizationNavigation={
        <OrganizationSwitcher
          organizations={portal.organizations.data ?? []}
          currentSlug={portal.organizationSlug}
          pending={portal.organizations.isPending}
          failed={portal.organizations.isError}
          onRetry={() => void portal.organizations.refetch()}
          onSelect={portal.selectOrganization}
          onManage={portal.manageOrganizations}
        />
      }
      brand={
        <Link to="/" className="brand" aria-label={t(($) => $['customerShell.home'])}>
          <span className="brand-mark" aria-hidden="true">
            u
          </span>
          <span className="hidden md:inline">umbrine</span>
        </Link>
      }
    >
      <Outlet />
    </CustomerShell>
  );
}

import type { ComponentProps } from 'react';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { CustomerShell } from './CustomerShell';
import { OrganizationSwitcher } from './OrganizationSwitcher';

type OrganizationPortalShellProps = Omit<
  ComponentProps<typeof CustomerShell>,
  'brand' | 'organizationNavigation'
> & {
  organizationNavigation: ComponentProps<typeof OrganizationSwitcher>;
};

export function OrganizationPortalShell({
  organizationNavigation,
  ...props
}: OrganizationPortalShellProps) {
  const { t } = useTranslation('common');

  return (
    <CustomerShell
      {...props}
      organizationNavigation={<OrganizationSwitcher {...organizationNavigation} />}
      brand={
        <Link to="/" className="brand" aria-label={t(($) => $['customerShell.home'])}>
          <span className="brand-mark" aria-hidden="true">
            u
          </span>
          <span className="hidden md:inline">umbrine</span>
        </Link>
      }
    />
  );
}

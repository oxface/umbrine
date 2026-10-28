import type { ComponentProps } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Link, useParams } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { Badge } from '@umbrine/ui/components/badge';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { BusinessPermissionsPanel } from '../components/BusinessPermissionsPanel';
import { InvitationsPanel } from '../components/InvitationsPanel';
import { OrganizationGeneral } from '../components/OrganizationGeneral';
import { OrganizationMembers } from '../components/OrganizationMembers';
import { OrganizationHistory } from '../components/OrganizationHistory';
import { useOrganization } from '../hooks/useOrganization';

export function OrganizationView() {
  const { organizationSlug } = useParams({ from: '/organizations/$organizationSlug' });
  return <OrganizationDetails key={organizationSlug} organizationSlug={organizationSlug} />;
}
function OrganizationDetails({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('organization');

  const account = useAccount();
  const state = useOrganization(organizationSlug);
  const { organization } = state;
  if (organization.isPending)
    return <p role="status">{t(($) => $['organizationView.openingOrganization'])}</p>;
  if (organization.error)
    return (
      <>
        <Link to="/" search={{ manage: true }} className="back-link">
          {t(($) => $['organizationView.yourOrganizations'])}
        </Link>
        <ErrorMessage error={organization.error} />
      </>
    );
  const data = organization.data!;
  const items: ComponentProps<typeof RecordTabs>['items'] = [
    {
      value: 'general',
      label: t(($) => $['organizationView.general']),
      content: <OrganizationGeneral organizationSlug={organizationSlug} state={state} />,
    },
  ];
  if (data.canAdminister)
    items.push({
      value: 'membership',
      label: t(($) => $['organizationView.membership']),
      content: (
        <div className="grid items-start gap-6 lg:grid-cols-2">
          <OrganizationMembers state={state} currentUserId={account.user.id} />
          <InvitationsPanel organizationSlug={organizationSlug} />
        </div>
      ),
    });
  if (data.canManageBusinessGrants)
    items.push({
      value: 'permissions',
      label: t(($) => $['organizationView.permissions']),
      content: <BusinessPermissionsPanel organizationSlug={organizationSlug} />,
    });
  if (data.canAdminister)
    items.push({
      value: 'history',
      label: t(($) => $['organizationView.history']),
      content: <OrganizationHistory state={state} />,
    });
  return (
    <div className="space-y-6">
      <Link
        to="/"
        search={{ manage: true }}
        className="inline-flex text-sm text-muted-foreground hover:text-foreground"
      >
        {t(($) => $['organizationView.yourOrganizations'])}
      </Link>
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0">
          <p className="mb-2 text-xs font-medium uppercase tracking-widest text-muted-foreground">
            {t(($) => $['organizationView.organization'])}
          </p>
          <h1 className="mb-2 wrap-break-word">{data.name}</h1>
          <p className="mb-0 text-sm">
            {t(($) => $['organizationView.manageYourOrganizationSSettingsAndAccess'])}
          </p>
        </div>
        <Badge variant="secondary">
          {data.canAdminister
            ? t(($) => $['organizationView.administrator'])
            : t(($) => $['organizationView.member'])}
        </Badge>
      </div>
      <RecordTabs
        keepMounted
        label={t(($) => $['organizationView.organizationSections'])}
        items={items}
      />
    </div>
  );
}

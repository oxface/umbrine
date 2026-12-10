import { PageLayout } from '@umbrine/ui/components/page-layout';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useState, type ComponentProps } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { Badge } from '@umbrine/ui/components/badge';
import { QueryContent } from '@umbrine/ui/components/query-content';
import type { api } from '../api';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { OrganizationStructurePanel } from '../structure/OrganizationStructurePanel';
import { WorkingCalendarPanel } from '../calendar/WorkingCalendarPanel';
import { BusinessPermissionsPanel } from '../permissions/BusinessPermissionsPanel';
import { InvitationsPanel } from '../invitations/InvitationsPanel';
import { OrganizationGeneral } from './OrganizationGeneral';
import { OrganizationMembers } from '../membership/OrganizationMembers';
import { OrganizationHistory } from './OrganizationHistory';
import { useOrganizationPermissions } from '../useOrganizationPermissions';
import { ReportingCoverageWorkspace } from '../time-reporting/ReportingCoverageWorkspace';
import type { PeopleCoverageLocation } from '../time-reporting/ReportingCoveragePanel';
import { ReportingSettingsPanel } from '../time-reporting/ReportingSettingsPanel';
import { useOrganization } from './useOrganization';
import { CustomerCapabilityPanel } from '../operations/CustomerCapabilityPanel';
import { CustomerSupportPanel } from '../operations/CustomerSupportPanel';
import { InferenceAllowancePanel } from '../operations/InferenceAllowancePanel';

type OrganizationLocation = {
  organizationSlug: string;
  peopleCoverage?: PeopleCoverageLocation;
  showAbsenceAdjustments?: boolean;
};

export function OrganizationView({
  onCanonicalSlug,
  ...location
}: OrganizationLocation & { onCanonicalSlug: (slug: string) => void }) {
  const { t } = useTranslation('organization');
  const state = useOrganization(location.organizationSlug, onCanonicalSlug);

  return (
    <PageLayout>
      <Link
        to="/"
        search={{ manage: true }}
        className="inline-flex text-sm text-muted-foreground hover:text-foreground"
      >
        {t(($) => $['organizationView.yourOrganizations'])}
      </Link>
      <QueryContent
        state={state.organization}
        loading={t(($) => $['organizationView.openingOrganization'])}
      >
        {(data) => <OrganizationWorkspace {...location} data={data} state={state} />}
      </QueryContent>
    </PageLayout>
  );
}

function OrganizationWorkspace({
  organizationSlug,
  peopleCoverage,
  showAbsenceAdjustments,
  data,
  state,
}: OrganizationLocation & {
  data: Awaited<ReturnType<typeof api.organization>>;
  state: ReturnType<typeof useOrganization>;
}) {
  const { t } = useTranslation('organization');
  const { t: reporting } = useTranslation('timeReporting');
  const permissions = useOrganizationPermissions(organizationSlug);
  const [selectedTab, setSelectedTab] = useState<string>();
  const account = useAccount();

  const items: ComponentProps<typeof RecordTabs>['items'] = [
    {
      value: 'general',
      label: t(($) => $['organizationView.general']),
      content: <OrganizationGeneral state={state} />,
    },
    {
      value: 'structure',
      label: t(($) => $['structure.title']),
      content: (
        <OrganizationStructurePanel
          organizationSlug={organizationSlug}
          canManage={permissions.includes('organization.structure.manage')}
          canAssignLeads={permissions.includes('organization.structure.assign-unit-leads')}
          canViewPeople={
            permissions.includes('personnel.people.view') ||
            permissions.includes('personnel.people.manage')
          }
        />
      ),
    },
    {
      value: 'calendar',
      label: t(($) => $['workingCalendar.title']),
      content: (
        <WorkingCalendarPanel
          organizationSlug={organizationSlug}
          canAdminister={data.canAdminister}
        />
      ),
    },
  ];
  items.push({
    value: 'inference',
    label: t(($) => $['inference.title']),
    content: (
      <InferenceAllowancePanel
        organizationSlug={organizationSlug}
        visible={selectedTab === 'inference'}
      />
    ),
  });
  if (permissions.includes('time-reporting.coverage.view'))
    items.push({
      value: 'reporting-coverage',
      label: reporting(($) => $.coverage),
      content: (
        <ReportingCoverageWorkspace
          organizationSlug={organizationSlug}
          peopleCoverage={peopleCoverage}
          showAbsenceAdjustments={showAbsenceAdjustments}
          canClose={permissions.includes('time-reporting.months.close')}
          canApproveAbsence={permissions.includes('time-reporting.absence-adjustments.approve')}
        />
      ),
    });
  if (permissions.includes('time-reporting.settings.manage'))
    items.push({
      value: 'time-reporting',
      label: reporting(($) => $.title),
      content: <ReportingSettingsPanel organizationSlug={organizationSlug} />,
    });
  if (data.canAdminister || data.canManageBusinessGrants)
    items.push({
      value: 'membership',
      label: t(($) => $['organizationView.membership']),
      content: (
        <div className={data.canAdminister ? 'grid items-start gap-6 lg:grid-cols-2' : undefined}>
          <OrganizationMembers
            state={state}
            currentUserId={account.user.id}
            organizationSlug={organizationSlug}
          />
          {data.canAdminister && <InvitationsPanel organizationSlug={organizationSlug} />}
        </div>
      ),
    });
  if (data.canAdminister)
    items.push({
      value: 'capabilities',
      label: t(($) => $['capabilities.title']),
      content: (
        <CustomerCapabilityPanel
          organizationSlug={organizationSlug}
          visible={selectedTab === 'capabilities'}
        />
      ),
    });
  if (permissions.includes('organization.support.approve'))
    items.push({
      value: 'support',
      label: t(($) => $['support.title']),
      content: (
        <CustomerSupportPanel
          organizationSlug={organizationSlug}
          visible={selectedTab === 'support'}
        />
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
    <>
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0">
          <p className="mb-2 text-xs font-medium uppercase tracking-widest text-muted-foreground">
            {t(($) => $['organizationView.organization'])}
          </p>
          <div className="flex items-start gap-2">
            <h1 className="mb-2 wrap-break-word">{data.name}</h1>
            {selectedTab === 'structure' ? (
              <ContextHelp
                article="organization/structure"
                label={t(($) => $['structure.title'])}
              />
            ) : selectedTab === 'calendar' ? (
              <ContextHelp
                article="organization/handbook-calendar"
                section="calendar"
                label={t(($) => $['workingCalendar.title'])}
              />
            ) : (
              <ContextHelp
                article="organization/access"
                section={
                  selectedTab === 'membership'
                    ? 'readmission'
                    : selectedTab === 'support'
                      ? 'support'
                      : 'permissions'
                }
                label={t(($) => $['organizationView.organization'])}
              />
            )}
          </div>
          <p className="mb-0 text-sm">
            {t(($) => $['organizationView.manageYourOrganizationSSettingsAndAccess'])}
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          {data.isDemo && <Badge variant="outline">{t(($) => $['organizationsView.demo'])}</Badge>}
          <Badge variant="secondary">
            {data.canAdminister
              ? t(($) => $['organizationView.administrator'])
              : t(($) => $['organizationView.member'])}
          </Badge>
        </div>
      </div>
      <RecordTabs
        keepMounted
        value={
          selectedTab ??
          (peopleCoverage || showAbsenceAdjustments ? 'reporting-coverage' : 'general')
        }
        onValueChange={setSelectedTab}
        label={t(($) => $['organizationView.organizationSections'])}
        items={items}
      />
    </>
  );
}

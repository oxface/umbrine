import { useState } from 'react';
import { useStaffSession } from '@umbrine/auth/staff';
import { Badge } from '@umbrine/ui/components/badge';
import { Link } from '@tanstack/react-router';
import { useTranslation, formatNumber } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { ExpertPublishingView } from '../operations/ExpertPublishingView';
import { InferenceRunsView } from '../operations/InferenceRunsView';
import { OperatorSupportView } from '../operations/OperatorSupportView';
import { OrganizationAvailabilityView } from '../organizations/OrganizationAvailabilityView';
import { useAllowance } from './useAllowance';
import { AllowanceEditor } from './AllowanceEditor';
export function AllowanceView({
  slug,
  sections,
}: {
  slug?: string;
  sections?: RecordSectionControl;
}) {
  const { t } = useTranslation('operator');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const [tab, setTab] = useState('overview');
  const active = sections?.value ?? tab;
  const staff = useStaffSession();
  const state = useAllowance(slug, page, active === 'history');
  return (
    <div className="space-y-6">
      <Link to="/">← {t(($) => $.back)}</Link>
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="m-0">
          {slug ? (state.organization.data?.name ?? slug) : t(($) => $.installation)}
        </h1>
        {state.organization.data?.isDemo && <Badge variant="secondary">{t(($) => $.demo)}</Badge>}
      </div>
      <p className="text-sm text-muted-foreground">
        {t(($) => (slug ? $.organizationDescription : $.installationDescription))}
      </p>
      <RecordTabs
        label={t(($) => (slug ? $.organizationSections : $.allowance))}
        value={active}
        onValueChange={sections?.onValueChange ?? setTab}
        keepMounted
        items={[
          {
            value: 'overview',
            label: t(($) => $.overview),
            content: (
              <QueryContent state={state.query} loading={t(($) => $.loading)}>
                {(data) => <AllowanceEditor key={data.policy.version} data={data} state={state} />}
              </QueryContent>
            ),
          },
          {
            value: 'history',
            label: t(($) => $.history),
            content: (
              <>
                <AuditHistory
                  title={t(($) => $.history)}
                  entries={state.history.data?.items}
                  pending={state.history.isPending}
                  error={state.history.error}
                  actorName={(id) =>
                    state.history.data?.items.find((entry) => entry.actorId === id)?.details
                      ?.actorName
                  }
                  renderEvent={(entry) => ({
                    title: t(($) => (entry.details ? $.changed : $.unknown)),
                    details: entry.details && (
                      <div className="space-y-2">
                        <p className="m-0">{entry.details.reason}</p>
                        <p className="m-0">
                          {t(($) => $.change, {
                            beforeCalls: formatNumber(Number(entry.details.before.monthlyCalls)),
                            beforeTokens: formatNumber(Number(entry.details.before.monthlyTokens)),
                            afterCalls: formatNumber(Number(entry.details.after.monthlyCalls)),
                            afterTokens: formatNumber(Number(entry.details.after.monthlyTokens)),
                          })}
                        </p>
                      </div>
                    ),
                  })}
                />
                <CollectionPagination
                  total={Number(state.history.data?.totalCount ?? 0)}
                  pageIndex={page.pageIndex}
                  pageSize={page.pageSize}
                  onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
                  onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
                />
              </>
            ),
          },
          ...(slug
            ? [
                {
                  value: 'availability',
                  label: t(($) => $.availability),
                  content: (
                    <OrganizationAvailabilityView slug={slug} visible={active === 'availability'} />
                  ),
                },
                {
                  value: 'capabilities',
                  label: t(($) => $.capabilities),
                  content: <ExpertPublishingView slug={slug} visible={active === 'capabilities'} />,
                },
                {
                  value: 'inference-runs',
                  label: t(($) => $.inferenceRuns),
                  content: active === 'inference-runs' && <InferenceRunsView slug={slug} />,
                },
                ...(staff.data?.canManageSupport
                  ? [
                      {
                        value: 'support',
                        label: t(($) => $.support),
                        content: <OperatorSupportView slug={slug} visible={active === 'support'} />,
                      },
                    ]
                  : []),
              ]
            : []),
        ]}
      />
    </div>
  );
}

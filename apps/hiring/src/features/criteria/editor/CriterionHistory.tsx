import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { api } from '../api';
import { CriterionHistorySnapshot } from './CriterionHistorySnapshot';

export function CriterionHistory({
  organizationSlug,
  criterionSlug,
}: {
  organizationSlug: string;
  criterionSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: ['criterion-history', account.user.id, organizationSlug, criterionSlug, page],
    queryFn: () => api.getHistory(organizationSlug, criterionSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  const titles: Record<string, string> = {
    'criterion.created': t(($) => $['history.criterion.created']),
    'criterion.draft-saved': t(($) => $['history.criterion.draft-saved']),
    'criterion.published': t(($) => $['history.criterion.published']),
    'criterion.revision-started': t(($) => $['history.criterion.revision-started']),
    'criterion.proposal-applied': t(($) => $['history.criterion.proposal-applied']),
  };
  return (
    <div className="space-y-3">
      <AuditHistory
        title={t(($) => $['history'])}
        entries={query.data?.items}
        pending={query.isPending}
        error={query.error}
        actorName={(id) => (id === account.user.id ? account.user.displayName : undefined)}
        renderEvent={(entry) => ({
          details:
            Number(entry.schemaVersion) === 1 ? (
              <CriterionHistorySnapshot payload={entry.details} />
            ) : undefined,
          title:
            Number(entry.schemaVersion) === 1
              ? (titles[entry.action] ?? t(($) => $['unknownEvent']))
              : t(($) => $['unknownEvent']),
        })}
      />
      <CollectionPagination
        total={Number(query.data?.totalCount ?? 0)}
        {...page}
        onPageChange={(pageIndex) => setPage((previous) => ({ ...previous, pageIndex }))}
        onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
      />
    </div>
  );
}

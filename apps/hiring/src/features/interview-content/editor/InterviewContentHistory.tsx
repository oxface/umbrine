import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { api } from '../api';
import { InterviewContentHistorySnapshot } from './InterviewContentHistorySnapshot';

export function InterviewContentHistory({
  organizationSlug,
  itemSlug,
}: {
  organizationSlug: string;
  itemSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: ['interview-content-history', account.user.id, organizationSlug, itemSlug, page],
    queryFn: () => api.getHistory(organizationSlug, itemSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  const titles: Record<string, string> = {
    'interview-content.archived': t(($) => $['content.history.archived']),
    'interview-content.restored': t(($) => $['content.history.restored']),
    'interview-content.created': t(($) => $['content.history.created']),
    'interview-content.draft-saved': t(($) => $['content.history.draft-saved']),
    'interview-content.published': t(($) => $['content.history.published']),
    'interview-content.revision-started': t(($) => $['content.history.revision-started']),
    'interview-content.proposal-applied': t(($) => $['content.history.proposal-applied']),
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
              <InterviewContentHistorySnapshot payload={entry.details} />
            ) : undefined,
          title:
            Number(entry.schemaVersion) === 1
              ? (titles[entry.action] ?? t(($) => $['content.unknownEvent']))
              : t(($) => $['content.unknownEvent']),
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

import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { blueprintApi } from './api';
import { OpeningBlueprintHistorySnapshot } from './OpeningBlueprintHistorySnapshot';
export function OpeningBlueprintHistory({
  organizationSlug,
  openingSlug,
}: {
  organizationSlug: string;
  openingSlug: string;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: ['opening-blueprint-history', account.user.id, organizationSlug, openingSlug, page],
    queryFn: () => blueprintApi.history(organizationSlug, openingSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid gap-3">
      <AuditHistory
        title={t(($) => $['history'])}
        entries={query.data?.items}
        pending={query.isPending}
        error={query.error}
        actorName={(id) => (id === account.user.id ? account.user.displayName : undefined)}
        renderEvent={(entry) => ({
          title:
            Number(entry.schemaVersion) !== 1
              ? t(($) => $['content.unknownEvent'])
              : entry.action === 'opening.blueprint-proposal-applied'
                ? t(($) => $['blueprint.history.applied'])
                : entry.action === 'opening.blueprint-saved'
                  ? t(($) => $['blueprint.history.saved'])
                  : t(($) => $['content.unknownEvent']),
          details:
            Number(entry.schemaVersion) === 1 ? (
              <OpeningBlueprintHistorySnapshot payload={entry.details} />
            ) : undefined,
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

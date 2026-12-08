import { useState } from 'react';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { confirmedHiresApi, type ConfirmedHireItem } from './api';
import { ConfirmedHirePanel } from './ConfirmedHirePanel';

export function ConfirmedHiresView({
  organizationSlug,
  selectedHire,
  onCloseRecord,
}: {
  organizationSlug: string;
  selectedHire?: string;
  onCloseRecord: () => void;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: ['confirmed-hires', user.id, organizationSlug, page],
    queryFn: () => confirmedHiresApi.list(organizationSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, ConfirmedHireItem>[] = [
    {
      id: 'candidate',
      header: t(($) => $['confirmedHires.candidate']),
      accessorKey: 'candidateName',
    },
    { id: 'opening', header: t(($) => $['confirmedHires.opening']), accessorKey: 'openingName' },
    { id: 'start', header: t(($) => $['confirmedHires.start']), accessorKey: 'startOn' },
    {
      id: 'employment',
      header: t(($) => $['confirmedHires.status']),
      accessorFn: (hire) =>
        t(
          ($) =>
            $[
              hire.sourceWithdrawn
                ? 'confirmedHires.withdrawn'
                : hire.employmentRecorded
                  ? 'confirmedHires.recorded'
                  : 'confirmedHires.pending'
            ],
        ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    getRowId: (hire) => hire.considerationSlug,
    manualPagination: true,
    enableSorting: false,
  });

  return (
    <PageLayout>
      <header>
        <div className="flex items-start gap-2">
          <h1 className="mb-2">{t(($) => $['confirmedHires.title'])}</h1>
          <ContextHelp
            article="hiring/progression"
            section="personnel"
            label={t(($) => $['confirmedHires.title'])}
          />
        </div>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['confirmedHires.help'])}</p>
      </header>
      <QueryContent state={query} loading={t(($) => $['confirmedHires.loading'])}>
        {(result) =>
          result.items.length ? (
            <div className="grid gap-3">
              <CollectionResults
                table={table}
                label={t(($) => $['confirmedHires.title'])}
                identityColumn="candidate"
                recordLabel={(hire) => hire.candidateName}
                recordLink={(hire) => (
                  <Link
                    to="/organizations/$organizationSlug/confirmed-hires"
                    params={{ organizationSlug }}
                    search={{ hire: hire.considerationSlug }}
                  />
                )}
                selectedRecordId={selectedHire}
              />
              <CollectionPagination
                {...page}
                total={Number(result.totalCount)}
                onPageChange={(pageIndex) => setPage((previous) => ({ ...previous, pageIndex }))}
                onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
              />
            </div>
          ) : page.pageIndex > 0 && Number(result.totalCount) > 0 ? (
            <div className="grid justify-items-start gap-3">
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $['confirmedHires.emptyPage'])}
              </p>
              <Button
                variant="outline"
                onClick={() => setPage((previous) => ({ ...previous, pageIndex: 0 }))}
              >
                {t(($) => $['confirmedHires.firstPage'])}
              </Button>
            </div>
          ) : (
            <p className="text-sm text-muted-foreground">{t(($) => $['confirmedHires.empty'])}</p>
          )
        }
      </QueryContent>
      {selectedHire && (
        <ConfirmedHirePanel
          key={selectedHire}
          organizationSlug={organizationSlug}
          considerationSlug={selectedHire}
          onClose={onCloseRecord}
        />
      )}
    </PageLayout>
  );
}

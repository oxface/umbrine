import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { TextField } from '@umbrine/ui/components/text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { useOrganizations } from '../hooks/useOrganizations';
export function OrganizationsView() {
  const { t } = useTranslation('operator');
  const { list, query, table } = useOrganizations();
  return (
    <div className="space-y-6">
      <div>
        <h1>{t(($) => $.organizations)}</h1>
        <p>{t(($) => $.description)}</p>
      </div>
      <TextField
        label={t(($) => $.search)}
        value={list.search}
        onChange={list.setSearch}
        maxLength={200}
      />
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) => (
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            {data.items.length ? (
              <CollectionResults
                table={table}
                label={t(($) => $.organizations)}
                identityColumn="name"
                recordLabel={(row) => row.name}
                recordLink={(row) => <Link to="/organizations/$slug" params={{ slug: row.slug }} />}
              />
            ) : (
              <p className="p-5">{t(($) => $.empty)}</p>
            )}
            <CollectionPagination
              total={Number(data.totalCount)}
              pageIndex={list.page.pageIndex}
              pageSize={list.page.pageSize}
              onPageChange={list.setPageIndex}
              onPageSizeChange={list.setPageSize}
            />
          </div>
        )}
      </QueryContent>
    </div>
  );
}

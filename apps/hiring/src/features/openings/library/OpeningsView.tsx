import { ContextHelp } from '@umbrine/app-shell/help';
import { useOpeningsList } from './useOpeningsList';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon } from 'lucide-react';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
export function OpeningsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const { list, query, create, table, permissions } = useOpeningsList(organizationSlug);
  return (
    <div className="grid gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1 className="mb-2">{t(($) => $['openings.title'])}</h1>
            <ContextHelp
              article="hiring/preparation"
              section="opening"
              label={t(($) => $['openings.title'])}
            />
          </div>
          <p className="m-0 text-sm">{t(($) => $['openings.description'])}</p>
        </div>
        {permissions.canMaintainOpenings && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $['openings.new'])}
          </Button>
        )}
      </div>
      <ErrorMessage error={query.error ?? create.error ?? permissions.error} />
      <TextField
        label={t(($) => $['openings.search'])}
        value={list.search}
        onChange={list.setSearch}
      />
      <section
        aria-label={t(($) => $['openings.title'])}
        aria-busy={query.isPending}
        className="overflow-hidden rounded-xl border border-border bg-card"
      >
        {query.isPending || (query.isFetching && !query.data?.items.length) ? (
          <p role="status" className="p-5">
            {t(($) => $['openings.loading'])}
          </p>
        ) : query.data?.items.length ? (
          <CollectionResults
            table={table}
            label={t(($) => $['openings.title'])}
            identityColumn="name"
            recordLabel={(row) => row.name || t(($) => $['openings.untitled'])}
            recordLink={(row) => (
              <Link
                to="/organizations/$organizationSlug/openings/$openingSlug"
                params={{ organizationSlug, openingSlug: row.slug }}
              />
            )}
          />
        ) : (
          !query.error && (
            <p className="p-5">{t(($) => $[list.search ? 'openings.empty' : 'openings.first'])}</p>
          )
        )}
        <CollectionPagination
          total={Number(query.data?.totalCount ?? 0)}
          {...list.page}
          onPageChange={list.setPageIndex}
          onPageSizeChange={list.setPageSize}
        />
      </section>
    </div>
  );
}

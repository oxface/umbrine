import { useCandidatesList } from './useCandidatesList';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon } from 'lucide-react';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
export function CandidatesView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const { list, query, create, table, permissions } = useCandidatesList(organizationSlug);
  return (
    <div className="grid gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="mb-2">{t(($) => $['candidate.title'])}</h1>
          <p className="m-0 text-sm">{t(($) => $['candidate.description'])}</p>
        </div>
        {permissions.canMaintainCandidates && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $['candidate.new'])}
          </Button>
        )}
      </div>
      <ErrorMessage error={query.error ?? create.error ?? permissions.error} />
      <TextField
        label={t(($) => $['candidate.search'])}
        value={list.search}
        onChange={list.setSearch}
      />
      <FieldSelect
        label={t(($) => $['candidate.state'])}
        value={list.state || 'active'}
        onChange={list.setState}
        options={['active', 'archived', 'all'].map((value) => ({
          value,
          label: t(
            ($) =>
              $[
                value === 'active'
                  ? 'record.active'
                  : value === 'archived'
                    ? 'record.archived'
                    : 'record.all'
              ],
          ),
        }))}
      />
      <div className="overflow-hidden rounded-xl border border-border bg-card">
        {query.isPending ? (
          <p role="status" className="p-5">
            {t(($) => $['candidate.loading'])}
          </p>
        ) : query.data?.items.length ? (
          <CollectionResults
            table={table}
            label={t(($) => $['candidate.title'])}
            identityColumn="name"
            recordLabel={(row) => row.name || t(($) => $['candidate.untitled'])}
            recordLink={(row) => (
              <Link
                to="/organizations/$organizationSlug/candidates/$candidateSlug"
                params={{ organizationSlug, candidateSlug: row.slug }}
              />
            )}
          />
        ) : (
          !query.error && <p className="p-5">{t(($) => $['candidate.empty'])}</p>
        )}
        <CollectionPagination
          total={Number(query.data?.totalCount ?? 0)}
          {...list.page}
          onPageChange={list.setPageIndex}
          onPageSizeChange={list.setPageSize}
        />
      </div>
    </div>
  );
}

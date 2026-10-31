import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { openingTypesApi } from '../api';

export function OpeningTypeHistory({
  organizationSlug,
  slug,
}: {
  organizationSlug: string;
  slug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: ['opening-type-history', account.user.id, organizationSlug, slug, page],
    queryFn: () => openingTypesApi.getHistory(organizationSlug, slug, page),
    meta: { errorDisplay: 'inline' },
  });
  const titles: Record<string, string> = {
    'opening-type.proposal-applied': t(($) => $['types.history.proposal-applied']),
    'opening-type.created': t(($) => $['types.history.created']),
    'opening-type.draft-saved': t(($) => $['types.history.draft-saved']),
    'opening-type.published': t(($) => $['types.history.published']),
    'opening-type.revision-started': t(($) => $['types.history.revision-started']),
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
          title:
            Number(entry.schemaVersion) === 1
              ? (titles[entry.action] ?? t(($) => $['types.history.unknown']))
              : t(($) => $['types.history.unknown']),
          details:
            Number(entry.schemaVersion) === 1 ? (
              <OpeningTypeSnapshot payload={entry.details} />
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

function OpeningTypeSnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  if (!payload || typeof payload !== 'object' || !('Revision' in payload)) return null;
  const revision = payload.Revision;
  if (!revision || typeof revision !== 'object' || !('Content' in revision)) return null;
  const content = revision.Content;
  if (!content || typeof content !== 'object') return null;
  const field = (name: string) =>
    name in content && typeof content[name as keyof typeof content] === 'string'
      ? String(content[name as keyof typeof content])
      : '';
  const criteria =
    'Criteria' in revision && Array.isArray(revision.Criteria)
      ? (revision.Criteria as unknown[])
      : [];
  return (
    <div className="grid gap-3 text-sm">
      <p className="m-0 font-medium wrap-break-word">{field('Name')}</p>
      <p className="m-0 whitespace-pre-wrap wrap-break-word">{field('Description')}</p>
      {field('BackgroundNotes') && (
        <div>
          <h4 className="text-sm font-medium">{t(($) => $['context'])}</h4>
          <p className="whitespace-pre-wrap wrap-break-word">{field('BackgroundNotes')}</p>
        </div>
      )}
      <h4 className="m-0 text-sm font-medium">{t(($) => $['types.scope'])}</h4>
      <ol className="m-0 grid gap-2 pl-5">
        {criteria.map((value, index) => {
          if (
            !value ||
            typeof value !== 'object' ||
            !('Content' in value) ||
            !('Revision' in value)
          )
            return null;
          const criterion = value.Content;
          if (
            !criterion ||
            typeof criterion !== 'object' ||
            !('Name' in criterion) ||
            typeof criterion.Name !== 'string'
          )
            return null;
          return (
            <li key={index} className="wrap-break-word">
              {criterion.Name} · {t(($) => $['revision'], { number: Number(value.Revision) })}
            </li>
          );
        })}
      </ol>
    </div>
  );
}

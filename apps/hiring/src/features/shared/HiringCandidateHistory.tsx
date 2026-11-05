import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Markdown } from '@umbrine/ui/components/markdown';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { candidatesApi } from '../candidates/api';
import { considerationsApi } from '../considerations/api';
const eventKeys = {
  'candidate.created': 'candidate.created',
  'candidate.saved': 'candidate.saved',
  'candidate.archived': 'candidate.archived',
  'candidate.restored': 'candidate.restored',
  'consideration.created': 'cases.created',
  'consideration.context-saved': 'cases.saved',
  'consideration.archived': 'cases.archived',
  'consideration.restored': 'cases.restored',
  'consideration.brief-saved': 'brief.saved',
  'consideration.brief-applied': 'brief.applied',
} as const;
export function HiringCandidateHistory({
  organizationSlug,
  slug,
  kind,
}: {
  organizationSlug: string;
  slug: string;
  kind: 'candidate' | 'consideration';
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: [`${kind}-history`, account.user.id, organizationSlug, slug, page],
    queryFn: () =>
      kind === 'candidate'
        ? candidatesApi.history(organizationSlug, slug, page)
        : considerationsApi.history(organizationSlug, slug, page),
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
            Number(entry.schemaVersion) === 1 && entry.action in eventKeys
              ? t(($) => $[eventKeys[entry.action as keyof typeof eventKeys]])
              : t(($) => $['unknownEvent']),
          details:
            Number(entry.schemaVersion) === 1 ? (
              <CandidateHistorySnapshot payload={entry.details} />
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
function CandidateHistorySnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  if (!payload || typeof payload !== 'object') return null;
  const data = payload as Record<string, unknown>;
  const profile = (data.Profile ?? {}) as Record<string, unknown>;
  const context = (data.Context ?? {}) as Record<string, unknown>;
  const brief = (data.Brief ?? {}) as Record<string, unknown>;
  const rows = [
    ['candidate.name', profile.Name],
    ['candidate.email', profile.Email],
    ['candidate.external', profile.ExternalReference],
    ['cases.cv', context.CvText],
    ['cases.screening', context.ScreeningNotes],
    ['brief.summary', brief.Summary],
  ] as const;
  return (
    <dl className="grid gap-3">
      {rows
        .filter(([, value]) => typeof value === 'string' && value)
        .map(([key, value]) => (
          <div key={key}>
            <dt className="text-xs font-medium">{t(($) => $[key])}</dt>
            <dd className="m-0 text-sm wrap-break-word">
              {key === 'cases.cv' || key === 'cases.screening' ? (
                <Markdown>{String(value)}</Markdown>
              ) : (
                <span className="whitespace-pre-wrap">{String(value)}</span>
              )}
            </dd>
          </div>
        ))}
    </dl>
  );
}

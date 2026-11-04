import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { interviewersApi } from './api';

export function InterviewerExpertiseHistory({
  organizationSlug,
  personSlug,
}: {
  organizationSlug: string;
  personSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: [
      'interviewer-expertise-history',
      account.user.id,
      organizationSlug,
      personSlug,
      page,
    ],
    queryFn: () => interviewersApi.history(organizationSlug, personSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-3">
      <AuditHistory
        title={t(($) => $['history'])}
        entries={query.data?.items}
        pending={query.isPending}
        error={query.error}
        actorName={(id) => (id === account.user.id ? account.user.displayName : undefined)}
        renderEvent={(entry) => ({
          title: t(
            ($) =>
              $[
                Number(entry.schemaVersion) !== 1
                  ? 'expertise.history.unknown'
                  : entry.action === 'interviewer.registered'
                    ? 'registry.registered'
                    : entry.action === 'interviewer.expertise-saved'
                      ? 'expertise.history.saved'
                      : 'expertise.history.unknown'
              ],
          ),
          details:
            Number(entry.schemaVersion) === 1 ? (
              <ExpertiseSnapshot payload={entry.details} />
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
function ExpertiseSnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  if (!payload || typeof payload !== 'object' || !('Expertise' in payload)) return null;
  const profile = payload.Expertise;
  if (!profile || typeof profile !== 'object') return null;
  const names =
    'Criteria' in profile && Array.isArray(profile.Criteria)
      ? profile.Criteria.flatMap((item: unknown) =>
          item && typeof item === 'object' && 'Name' in item && typeof item.Name === 'string'
            ? [
                item.Name +
                  ('MaximumLevelLabel' in item && typeof item.MaximumLevelLabel === 'string'
                    ? ` · ${item.MaximumLevelLabel}`
                    : '') +
                  ('Qualification' in item &&
                  item.Qualification &&
                  typeof item.Qualification === 'object' &&
                  'TechnologyContext' in item.Qualification &&
                  typeof item.Qualification.TechnologyContext === 'string'
                    ? ` · ${item.Qualification.TechnologyContext}`
                    : ''),
              ]
            : [],
        )
      : [];
  const technologies =
    'Technologies' in profile && Array.isArray(profile.Technologies)
      ? profile.Technologies.filter((item: unknown): item is string => typeof item === 'string')
      : [];
  return (
    <div className="grid gap-3 text-sm">
      {'IsAcceptingInterviews' in profile && (
        <p className="m-0">
          {t(($) => $[profile.IsAcceptingInterviews ? 'registry.accepting' : 'registry.paused'])}
        </p>
      )}
      <p className="m-0">
        <strong>{t(($) => $['expertise.criteria'])}:</strong> {names.join(', ')}
      </p>
      <p className="m-0">
        <strong>{t(($) => $['pool.technologies'])}:</strong> {technologies.join(', ')}
      </p>
      {'Notes' in profile && typeof profile.Notes === 'string' && (
        <p className="m-0 whitespace-pre-wrap">{profile.Notes}</p>
      )}
    </div>
  );
}

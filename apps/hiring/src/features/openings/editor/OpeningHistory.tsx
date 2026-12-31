import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { OpeningPreparationHistory } from '../preparation/OpeningPreparationHistory';
import { openingsApi } from '../api';

export function OpeningHistory({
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
    queryKey: ['opening-history', account.user.id, organizationSlug, slug, page],
    queryFn: () => openingsApi.getHistory(organizationSlug, slug, page),
    meta: { errorDisplay: 'inline' },
  });
  const titles: Record<string, string> = {
    'opening.team-assigned': t(($) => $['preparation.history.team']),
    'opening.preparation-reviewed': t(($) => $['preparation.history.review']),
    'opening.proposal-applied': t(($) => $['openings.history.proposal-applied']),
    'opening.interviewer-pool-saved': t(($) => $['pool.history.saved']),
    'opening.created': t(($) => $['openings.history.created']),
    'opening.draft-saved': t(($) => $['openings.history.draft-saved']),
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
              ? (titles[entry.action] ?? t(($) => $['openings.history.unknown']))
              : t(($) => $['openings.history.unknown']),
          details:
            Number(entry.schemaVersion) !== 1 ? undefined : entry.details == null ? (
              // The server withholds snapshots guarded by permissions this viewer lacks.
              <p className="m-0 italic">{t(($) => $['history.detailsWithheld'])}</p>
            ) : (
              <div className="grid gap-4">
                <OpeningPreparationHistory payload={entry.details} />
                <OpeningSnapshot payload={entry.details} />
              </div>
            ),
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

function record(value: unknown): Record<string, unknown> | null {
  return value && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : null;
}
function text(value: unknown) {
  return typeof value === 'string' ? value : '';
}
function OpeningSnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  const detail = record(record(payload)?.Opening);
  const draft = record(detail?.Draft);
  if (!draft) return <OpeningPoolSnapshot payload={payload} />;
  const source = record(detail?.Source);
  const criteria = Array.isArray(source?.Criteria) ? source.Criteria : [];
  const requirements = Array.isArray(draft.Requirements) ? draft.Requirements : [];
  return (
    <div className="grid gap-3 text-sm">
      <p className="m-0 font-medium">{text(draft.Name)}</p>
      <p className="m-0 whitespace-pre-wrap">{text(draft.Description)}</p>
      {text(draft.BackgroundNotes) && (
        <div>
          <h4 className="text-sm">{t(($) => $['context'])}</h4>
          <p className="whitespace-pre-wrap">{text(draft.BackgroundNotes)}</p>
        </div>
      )}
      <ul className="m-0 grid gap-3 pl-4">
        {requirements.map((value, index) => {
          const requirement = record(value);
          if (!requirement) return null;
          const criterion = criteria
            .map(record)
            .find((item) => item?.CriterionSlug === requirement.CriterionSlug);
          const content = record(criterion?.Content);
          const levels = Array.isArray(content?.Levels) ? content.Levels : [];
          const target = levels
            .map(record)
            .find((level) => level?.Key === requirement.TargetLevelKey);
          const priority = requirement.Priority;
          return (
            <li key={index} className="space-y-1">
              <p className="m-0 font-medium">
                {text(content?.Name) || text(requirement.CriterionSlug)}
              </p>
              <p className="m-0">
                {requirement.IsExcluded === true
                  ? t(($) => $['openings.excluded'])
                  : text(target?.Label) ||
                    text(requirement.TargetLevelKey) ||
                    t(($) => $['openings.noTarget'])}
              </p>
              {(priority === 'Low' || priority === 'Normal' || priority === 'High') && (
                <p className="m-0">
                  {t(($) => $['openings.priority'])}: {t(($) => $[`openings.priority.${priority}`])}
                </p>
              )}
              <p className="m-0 whitespace-pre-wrap">{text(requirement.AssessmentNotes)}</p>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

function OpeningPoolSnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  const pool = record(record(payload)?.Pool);
  if (!pool) return null;
  const members = Array.isArray(pool.Members)
    ? pool.Members.map(record).filter((row) => row !== null)
    : [];
  return (
    <div className="grid gap-2 text-sm">
      <h4 className="m-0 text-sm font-semibold">{t(($) => $['pool.title'])}</h4>
      {members.length === 0 ? (
        <p className="m-0">{t(($) => $['pool.empty'])}</p>
      ) : (
        <ul className="m-0 grid gap-2 pl-4">
          {members.map((member) => (
            <li key={text(member.PersonId)}>
              {text(member.DisplayName) ||
                t(($) => $['pool.unknownMember'], { id: text(member.PersonId) })}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

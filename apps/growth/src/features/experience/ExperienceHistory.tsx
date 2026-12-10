import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { useState } from 'react';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { HistoryEntryDetails } from '../../shared/history/HistoryEntryDetails';
import { experienceApi } from './api';
import { experienceKeys } from './keys';
const actions = ['experience.created', 'experience.saved', 'experience.archived'] as const;
function object(value: unknown): Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : {};
}
function text(value: unknown): string {
  return typeof value === 'string' ? value : '';
}
export function ExperienceHistory({
  organizationSlug,
  userId,
  id,
  personSlug,
}: {
  organizationSlug: string;
  userId: string;
  id: string;
  personSlug?: string;
}) {
  const { t } = useTranslation('experience');
  const [page, setPage] = useState(0);
  const [size, setSize] = useState(25);
  const query = useQuery({
    queryKey: [...experienceKeys.history(userId, organizationSlug, personSlug, id), page, size],
    queryFn: () => experienceApi.history(organizationSlug, id, page, size, personSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <section className="space-y-4">
      <AuditHistory
        title={t(($) => $.history)}
        entries={query.data?.items}
        pending={query.isPending}
        error={query.error}
        renderEvent={(entry) => {
          const action = actions.find((a) => a === entry.action);
          return {
            title: action ? t(($) => $[action]) : entry.action,
            details: (
              <HistoryEntryDetails
                summary={t(($) => $.snapshot)}
                queryKey={experienceKeys.historyEntry(
                  userId,
                  organizationSlug,
                  personSlug,
                  id,
                  entry.id,
                )}
                load={() => experienceApi.historyEntry(organizationSlug, id, entry.id, personSlug)}
              >
                {(snapshot) => <ExperienceSnapshot details={snapshot.details} />}
              </HistoryEntryDetails>
            ),
          };
        }}
      />
      {query.data && (
        <CollectionPagination
          total={Number(query.data.totalCount)}
          pageIndex={page}
          pageSize={size}
          onPageChange={setPage}
          onPageSizeChange={(value) => {
            setSize(value);
            setPage(0);
          }}
        />
      )}
    </section>
  );
}
function ExperienceSnapshot({ details }: { details: unknown }) {
  const { t } = useTranslation('experience');
  const content = object(object(object(details).Snapshot).Content);
  return (
    <div className="space-y-2 text-sm">
      <p>{text(content.Title)}</p>
      <p>
        {text(content.StartsOn)} – {text(content.EndsOn)}
      </p>
      <p className="whitespace-pre-wrap">{text(content.Context)}</p>
      <p className="whitespace-pre-wrap">{text(content.Frequency)}</p>
      <p className="whitespace-pre-wrap">{text(content.Responsibilities)}</p>
      {Array.isArray(content.Skills) &&
        content.Skills.map((skill, index) => {
          const s = object(skill);
          return (
            <p key={index}>
              {text(s.SkillName)} ·{' '}
              {typeof s.ActiveMonths === 'number' || typeof s.ActiveMonths === 'string'
                ? String(s.ActiveMonths)
                : ''}{' '}
              {t(($) => $.months)}
            </p>
          );
        })}
    </div>
  );
}

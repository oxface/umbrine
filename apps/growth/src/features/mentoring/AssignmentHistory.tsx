import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { mentoringApi } from './api';
import { assessorsApi } from './assessors-api';

export function AssignmentHistory({
  organizationSlug,
  personSlug,
  userId,
  roadmapId,
}: {
  organizationSlug: string;
  personSlug: string;
  userId: string;
  roadmapId?: string;
}) {
  const { t } = useTranslation('mentoring');
  const { t: reviewText } = useTranslation('objectiveReviews');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const query = useQuery({
    queryKey: roadmapId
      ? ['growth-assessor-history', userId, organizationSlug, personSlug, roadmapId, page]
      : ['growth-assignment-history', userId, organizationSlug, personSlug, page],
    queryFn: () =>
      roadmapId
        ? assessorsApi.history(
            organizationSlug,
            personSlug,
            roadmapId,
            page.pageIndex,
            page.pageSize,
          )
        : mentoringApi.history(organizationSlug, personSlug, page.pageIndex, page.pageSize),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $.loading)}>
      {(data) => (
        <div className="space-y-4">
          {!data.items.length && <p>{t(($) => $.noHistory)}</p>}
          {data.items.map((entry) => {
            const details = object(entry.details);
            const snapshot = object(details.Snapshot);
            const assessors = Array.isArray(snapshot.Assessors) ? snapshot.Assessors : [];
            const participants = Array.isArray(snapshot.Participants) ? snapshot.Participants : [];
            return (
              <article key={entry.id} className="space-y-3 rounded-xl border border-border p-4">
                <h3>
                  {roadmapId
                    ? reviewText(($) => $.assignmentChanged)
                    : t(($) =>
                        entry.action === 'roadmap-participant.added' ? $.added : $.removed,
                      )}
                </h3>
                <p className="text-xs text-muted-foreground">
                  {t(($) => $.historyAttribution, {
                    date: formatDateTime(entry.occurredAt),
                    actor: entry.actorId,
                    version:
                      typeof details.Version === 'number' || typeof details.Version === 'string'
                        ? String(details.Version)
                        : '',
                  })}
                </p>
                {roadmapId ? (
                  <p>
                    {assessors
                      .map((value) => object(object(value).Actor).DisplayName)
                      .filter((name) => typeof name === 'string')
                      .join(', ') || reviewText(($) => $.unassigned)}
                  </p>
                ) : participants.length ? (
                  <ul>
                    {participants.map((value, index) => {
                      const person = object(value);
                      const kind =
                        person.Kind === 'mentor'
                          ? 'mentor'
                          : person.Kind === 'reader'
                            ? 'reader'
                            : null;
                      return (
                        <li key={index}>
                          {typeof person.DisplayName === 'string' ? person.DisplayName : ''}
                          {kind && ` · ${t(($) => $[kind])}`}
                        </li>
                      );
                    })}
                  </ul>
                ) : (
                  <p>{t(($) => $.noParticipants)}</p>
                )}
              </article>
            );
          })}
          <CollectionPagination
            total={Number(data.totalCount)}
            pageIndex={page.pageIndex}
            pageSize={page.pageSize}
            onPageChange={(pageIndex) => setPage((previous) => ({ ...previous, pageIndex }))}
            onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
          />
        </div>
      )}
    </QueryContent>
  );
}
function object(value: unknown): Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : {};
}

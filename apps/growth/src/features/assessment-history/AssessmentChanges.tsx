import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { HistoryEntryDetails } from '../../shared/history/HistoryEntryDetails';
import { assessmentApi } from './api';
import { AssessmentContent } from './AssessmentContent';
const actions = [
  'historical-assessment.created',
  'historical-assessment.saved',
  'historical-assessment.recorded',
  'historical-assessment.correction-started',
] as const;
export function AssessmentChanges({
  organizationSlug,
  userId,
  assessmentSlug,
  expanded = false,
}: {
  organizationSlug: string;
  userId: string;
  assessmentSlug: string;
  expanded?: boolean;
}) {
  const { t } = useTranslation('assessmentHistory');
  const [open, setOpen] = useState(expanded);
  const [page, setPage] = useState(0);
  const [size, setSize] = useState(25);
  const query = useQuery({
    queryKey: ['growth-assessment-history', userId, organizationSlug, assessmentSlug, page, size],
    queryFn: () => assessmentApi.history(organizationSlug, assessmentSlug, page, size),
    enabled: open,
    meta: { errorDisplay: 'inline' },
  });
  const content = (
    <>
      <ErrorMessage error={query.error} />
      {open && query.isPending && <p role="status">{t(($) => $.loading)}</p>}
      {query.data?.items.map((entry) => (
        <Snapshot
          key={entry.id}
          organizationSlug={organizationSlug}
          userId={userId}
          assessmentSlug={assessmentSlug}
          entry={entry}
        />
      ))}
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
    </>
  );
  return expanded ? (
    <section aria-label={t(($) => $.history)}>{content}</section>
  ) : (
    <details open={open} onToggle={(event) => setOpen(event.currentTarget.open)}>
      <summary className="cursor-pointer font-medium">{t(($) => $.history)}</summary>
      {content}
    </details>
  );
}
function Snapshot({
  organizationSlug,
  userId,
  assessmentSlug,
  entry,
}: {
  organizationSlug: string;
  userId: string;
  assessmentSlug: string;
  entry: Awaited<ReturnType<typeof assessmentApi.history>>['items'][number];
}) {
  const { t } = useTranslation('assessmentHistory');
  const action = actions.find((a) => a === entry.action);
  return (
    <HistoryEntryDetails
      summary={
        <>
          {action ? t(($) => $[action]) : t(($) => $.snapshot)} · {formatDateTime(entry.occurredAt)}{' '}
          · {t(($) => $.by, { actor: entry.actorId })}
        </>
      }
      queryKey={[
        'growth-assessment-history',
        userId,
        organizationSlug,
        assessmentSlug,
        'entry',
        entry.id,
      ]}
      load={() => assessmentApi.historyEntry(organizationSlug, assessmentSlug, entry.id)}
    >
      {(snapshot) => (
        <div className="min-w-0 space-y-4">
          {snapshot.reason && (
            <p className="whitespace-pre-wrap wrap-break-word">{snapshot.reason}</p>
          )}
          <AssessmentContent
            content={snapshot.record.content}
            comparisons={snapshot.record.comparisons}
          />
        </div>
      )}
    </HistoryEntryDetails>
  );
}

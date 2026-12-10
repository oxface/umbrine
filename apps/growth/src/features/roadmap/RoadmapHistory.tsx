import { useState } from 'react';
import { useQuery, type QueryKey } from '@tanstack/react-query';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { HistoryEntryDetails } from '../../shared/history/HistoryEntryDetails';
import { roadmapApi, type HistoryEntry, type HistorySummary } from './api';
import { sharedRoadmapsApi } from '../mentoring/api';
import { reviewApi } from '../objective-reviews/api';
import { SkillReference } from './SkillMapping';
const actions = [
  'roadmap.created',
  'roadmap.closed',
  'roadmap.plan-saved',
  'roadmap-objective.created',
  'roadmap-objective.saved',
  'roadmap-objective.started',
  'roadmap-objective.self-completed',
  'roadmap-objective.reopened',
  'roadmap-objective.cancelled',
  'roadmap-objective.accepted',
] as const;
function object(value: unknown): Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : {};
}
function text(value: unknown) {
  return typeof value === 'string' ? value : '';
}
function array(value: unknown): unknown[] {
  return Array.isArray(value) ? value : [];
}
export function RoadmapHistory({
  roadmapId,
  sharedPersonSlug,
  assignedObjectiveSlug,
  organizationSlug,
  userId,
  objectiveSlug,
}: {
  sharedPersonSlug?: string;
  assignedObjectiveSlug?: string;
  organizationSlug: string;
  userId: string;
  objectiveSlug?: string;
  roadmapId?: string;
}) {
  const { t } = useTranslation('roadmap');
  const [open, setOpen] = useState(false);
  const [page, setPage] = useState(0);
  const [size, setSize] = useState(25);
  const historyKey = [
    ...(assignedObjectiveSlug
      ? ['growth-review', userId, organizationSlug, assignedObjectiveSlug, 'history']
      : sharedPersonSlug
        ? ['growth-shared', userId, organizationSlug, sharedPersonSlug, 'history']
        : [
            objectiveSlug ? 'growth-objective-history' : 'growth-roadmap-history',
            userId,
            organizationSlug,
          ]),
    ...(objectiveSlug ? [objectiveSlug] : []),
    roadmapId,
  ];
  const query = useQuery({
    queryKey: [...historyKey, page, size],
    queryFn: () =>
      assignedObjectiveSlug
        ? reviewApi.history(organizationSlug, assignedObjectiveSlug, page, size)
        : sharedPersonSlug
          ? objectiveSlug
            ? sharedRoadmapsApi.objectiveHistory(
                organizationSlug,
                sharedPersonSlug,
                objectiveSlug,
                page,
                size,
              )
            : sharedRoadmapsApi.history(organizationSlug, sharedPersonSlug, page, size, roadmapId)
          : objectiveSlug
            ? roadmapApi.objectiveHistory(organizationSlug, objectiveSlug, page, size)
            : roadmapApi.history(organizationSlug, page, size, roadmapId),
    enabled: open,
    meta: { errorDisplay: 'inline' },
  });
  // Each entry is read through the same subject route as its page, so it repeats that admission.
  const loadEntry = (entryId: string): Promise<HistoryEntry> =>
    assignedObjectiveSlug
      ? reviewApi.historyEntry(organizationSlug, assignedObjectiveSlug, entryId)
      : sharedPersonSlug
        ? objectiveSlug
          ? sharedRoadmapsApi.objectiveHistoryEntry(
              organizationSlug,
              sharedPersonSlug,
              objectiveSlug,
              entryId,
            )
          : sharedRoadmapsApi.historyEntry(organizationSlug, sharedPersonSlug, entryId, roadmapId)
        : objectiveSlug
          ? roadmapApi.objectiveHistoryEntry(organizationSlug, objectiveSlug, entryId)
          : roadmapApi.historyEntry(organizationSlug, entryId, roadmapId);
  return (
    <details open={open} onToggle={(event) => setOpen(event.currentTarget.open)}>
      <summary className="cursor-pointer font-medium">{t(($) => $.history)}</summary>
      <p className="text-sm">{t(($) => $.historyHelp)}</p>
      <ErrorMessage error={query.error} />
      {open && query.isPending && <p role="status">{t(($) => $.loading)}</p>}
      {(!query.error ? query.data : undefined)?.items.map((entry) => (
        <HistorySnapshot
          sharedPersonSlug={sharedPersonSlug}
          assignedObjectiveSlug={assignedObjectiveSlug}
          key={entry.id}
          organizationSlug={organizationSlug}
          summary={entry}
          queryKey={[...historyKey, 'entry', entry.id]}
          load={() => loadEntry(entry.id)}
        />
      ))}
      {!query.error && query.data && (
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
    </details>
  );
}
function HistorySnapshot({
  sharedPersonSlug,
  assignedObjectiveSlug,
  organizationSlug,
  summary,
  queryKey,
  load,
}: {
  sharedPersonSlug?: string;
  assignedObjectiveSlug?: string;
  organizationSlug: string;
  summary: HistorySummary;
  queryKey: QueryKey;
  load: () => Promise<HistoryEntry>;
}) {
  const { t } = useTranslation('roadmap');
  const action = actions.find((item) => item === summary.action);
  return (
    <HistoryEntryDetails
      className="my-3 rounded-lg border border-border p-4"
      summary={
        <>
          {action ? t(($) => $[action]) : t(($) => $.change)} · {formatDateTime(summary.occurredAt)}{' '}
          · {summary.actorId}
        </>
      }
      queryKey={queryKey}
      load={load}
    >
      {(entry) => (
        <SnapshotContent
          sharedPersonSlug={sharedPersonSlug}
          assignedObjectiveSlug={assignedObjectiveSlug}
          organizationSlug={organizationSlug}
          entry={entry}
        />
      )}
    </HistoryEntryDetails>
  );
}
function SnapshotContent({
  sharedPersonSlug,
  assignedObjectiveSlug,
  organizationSlug,
  entry,
}: {
  sharedPersonSlug?: string;
  assignedObjectiveSlug?: string;
  organizationSlug: string;
  entry: HistoryEntry;
}) {
  const { t } = useTranslation('roadmap');
  const details = object(entry.details);
  const snapshot = object(details.Snapshot);
  const content = object(snapshot.Content);
  const title = text(content.Title) || text(snapshot.Title);
  const requirements = array(content.Requirements);
  const baselines = array(content.Baselines);
  return (
    <div className="space-y-3 whitespace-pre-wrap wrap-break-word text-sm">
      <p>
        {t(($) => $.historyVersion, {
          version:
            typeof details.Version === 'number' || typeof details.Version === 'string'
              ? String(details.Version)
              : '',
          actor: entry.actorId,
          date: formatDateTime(entry.occurredAt),
        })}
      </p>
      {title && <h3 className="text-base">{title}</h3>}
      {text(content.Activities) && <p>{text(content.Activities)}</p>}
      {text(content.EvidenceExpectations) && <p>{text(content.EvidenceExpectations)}</p>}
      {text(content.Notes) && <p>{text(content.Notes)}</p>}
      {text(snapshot.CompletionDescription) && <p>{text(snapshot.CompletionDescription)}</p>}
      {text(snapshot.CancellationReason) && <p>{text(snapshot.CancellationReason)}</p>}
      {[...requirements, ...baselines].map((value, index) => {
        const reference = object(value);
        return (
          <div key={index} className="space-y-2">
            <SkillReference
              sharedPersonSlug={sharedPersonSlug}
              assignedObjectiveSlug={assignedObjectiveSlug}
              organizationSlug={organizationSlug}
              requirement={{
                skillSlug: text(reference.SkillSlug),
                revision: Number(reference.Revision),
                levelKey: text(reference.LevelKey),
                pointKey: text(reference.PointKey) || null,
              }}
            />
            {text(reference.Source) &&
              (reference.SourceReviewId ? (
                <>
                  <p>{t(($) => $.approvedReviewSource, { date: text(reference.AssessedOn) })}</p>
                  <p>{text(reference.Notes)}</p>
                </>
              ) : (
                <>
                  <p>
                    {t(($) => $.provisional)} · {text(reference.AssessedOn)}
                  </p>
                  <p>{text(reference.Source)}</p>
                  <p>{text(reference.Notes)}</p>
                </>
              ))}
          </div>
        );
      })}
      {array(content.Progress).map((value, index) => {
        const progress = object(value);
        return (
          <div key={index} className="space-y-2 border-t border-border pt-3">
            <p>{text(progress.RecordedOn)}</p>
            <p>{text(progress.Notes)}</p>
            {array(progress.Evidence).map((item, position) => {
              const evidence = object(item);
              return (
                <div key={position} className="space-y-1">
                  <h4 className="text-sm font-medium">{text(evidence.Label)}</h4>
                  <p>{text(evidence.Url)}</p>
                  <p>{text(evidence.SuppliedText)}</p>
                </div>
              );
            })}
          </div>
        );
      })}
    </div>
  );
}

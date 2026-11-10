import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { Markdown } from '@umbrine/ui/components/markdown';
import { interviewsApi, type InterviewSession } from './api';

const events = {
  'interview.clock-changed': 'interviews.clockChanged',
  'interview.reference-updated': 'interviews.referenceUpdated',
  'interview.started': 'interviews.started',
  'interview.sharing-changed': 'interviews.sharingSaved',
  'interview.notes-saved': 'interviews.notesSaved',
} as const;
export function InterviewHistory({
  organizationSlug,
  session,
  kind,
}: {
  organizationSlug: string;
  session: InterviewSession;
  kind: 'session' | 'notes';
}) {
  const interviewSlug = session.slug;
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: [
      kind === 'notes' ? 'interview-notes-history' : 'interview-session-history',
      account.user.id,
      organizationSlug,
      interviewSlug,
      page,
    ],
    queryFn: () =>
      kind === 'notes'
        ? interviewsApi.notesHistory(organizationSlug, interviewSlug, page)
        : interviewsApi.history(organizationSlug, interviewSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid gap-3">
      <AuditHistory
        title={t(($) => $[kind === 'notes' ? 'interviews.notesHistory' : 'interviews.history'])}
        entries={query.data?.items}
        pending={query.isPending}
        error={query.error}
        actorName={(id) => (id === account.user.id ? account.user.displayName : undefined)}
        renderEvent={(entry) => ({
          title:
            Number(entry.schemaVersion) === 1 && entry.action in events
              ? t(($) => $[events[entry.action as keyof typeof events]])
              : t(($) => $['unknownEvent']),
          details:
            Number(entry.schemaVersion) === 1 ? (
              <InterviewHistoryDetails session={session} payload={entry.details} />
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
function InterviewHistoryDetails({
  payload,
  session,
}: {
  payload: unknown;
  session: InterviewSession;
}) {
  const { t } = useTranslation('hiring');
  if (!payload || typeof payload !== 'object') return null;
  const data = payload as Record<string, unknown>;
  return (
    <div className="grid gap-4">
      {typeof data.GeneralNotes === 'string' && (
        <div>
          <h3 className="mb-2 text-sm font-medium">{t(($) => $['interviews.generalNotes'])}</h3>
          <Markdown>{data.GeneralNotes}</Markdown>
        </div>
      )}
      {typeof data.SharedContext === 'string' && <Markdown>{data.SharedContext}</Markdown>}
      {typeof data.DisplayName === 'string' && (
        <p className="m-0 text-sm font-medium">{data.DisplayName}</p>
      )}
      {typeof data.IsShared === 'boolean' && (
        <p className="m-0 text-sm">
          {t(($) => $[data.IsShared ? 'interviews.shared' : 'interviews.notShared'])}
        </p>
      )}
      {Array.isArray(data.Evidence) &&
        data.Evidence.map((item: unknown, index) => {
          if (
            !item ||
            typeof item !== 'object' ||
            !('Text' in item) ||
            typeof item.Text !== 'string'
          )
            return null;
          const evidence = item as Record<string, unknown>;
          const section = session.sections.find((section) => section.key === evidence.SectionKey);
          const criterion = session.criteria.find(
            (criterion) => criterion.slug === evidence.CriterionSlug,
          );
          const material = section?.materials.find(
            (material) => material.slug === evidence.MaterialSlug,
          );
          return (
            <div key={index}>
              <p className="mb-2 text-xs font-medium">
                {[section?.title, criterion?.content.name, material?.content.text.name]
                  .filter(Boolean)
                  .join(' · ')}
              </p>
              <Markdown>{item.Text}</Markdown>
            </div>
          );
        })}
    </div>
  );
}

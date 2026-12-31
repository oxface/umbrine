import { PreparationHistorySnapshot } from '../considerations/preparation/PreparationHistorySnapshot';
import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Markdown } from '@umbrine/ui/components/markdown';
import { candidateBriefWarningKinds } from '../considerations/brief/candidate-brief-warnings';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { candidatesApi } from '../candidates/api';
import { considerationsApi } from '../considerations/api';
const eventKeys = {
  'candidate.created': 'candidate.created',
  'candidate.saved': 'candidate.saved',
  'candidate.sources-saved': 'candidate.sourcesSaved',
  'consideration.cv-refreshed': 'cases.cvRefreshed',
  'consideration.background-selected': 'cases.backgroundSelectedEvent',
  'consideration.background-removed': 'cases.backgroundRemovedEvent',
  'candidate.archived': 'candidate.archived',
  'candidate.restored': 'candidate.restored',
  'consideration.screening-decided': 'screening.history',
  'consideration.created': 'cases.created',
  'consideration.context-saved': 'cases.saved',
  'consideration.archived': 'cases.archived',
  'consideration.restored': 'cases.restored',
  'consideration.interview-prepared': 'interviewPreparation.saved',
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
            Number(entry.schemaVersion) !== 1 ? undefined : entry.details == null ? (
              // The server withholds snapshots guarded by permissions this viewer lacks.
              <p className="m-0 italic">{t(($) => $['history.detailsWithheld'])}</p>
            ) : (
              <CandidateHistorySnapshot payload={entry.details} />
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
function CandidateHistorySnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  if (!payload || typeof payload !== 'object') return null;
  const data = payload as Record<string, unknown>;
  if (data.Preparation) return <PreparationHistorySnapshot payload={data.Preparation} />;
  const sources = (data.Sources ?? {}) as Record<string, unknown>;
  const profile = (data.Profile ?? {}) as Record<string, unknown>;
  const context = (data.Context ?? {}) as Record<string, unknown>;
  const decision = data.ScreeningDecision as { Outcome?: unknown; Reason?: unknown } | undefined;
  const brief = (data.Brief ?? {}) as Record<string, unknown>;
  const warnings = (Array.isArray(brief.Findings) ? brief.Findings : []).flatMap(
    (finding: unknown) => {
      if (
        !finding ||
        typeof finding !== 'object' ||
        !('Warnings' in finding) ||
        !Array.isArray(finding.Warnings)
      )
        return [];
      return finding.Warnings.flatMap((warning: unknown) => {
        if (
          !warning ||
          typeof warning !== 'object' ||
          !('Message' in warning) ||
          typeof warning.Message !== 'string' ||
          !('Kind' in warning)
        )
          return [];
        const kind = candidateBriefWarningKinds.find((kind) => kind === warning.Kind);
        return kind ? [{ kind, message: warning.Message }] : [];
      });
    },
  );
  const rows = [
    ['candidate.name', profile.Name],
    ['candidate.email', profile.Email],
    ['candidate.externalSystem', profile.ExternalSystem],
    ['candidate.external', profile.ExternalReference],
    ['candidate.backgroundNotes', sources.BackgroundNotes ?? context.BackgroundNotes],
    ['cases.cv', sources.CvText ?? context.CvText],
    ['cases.screening', sources.ScreeningNotes ?? context.ScreeningNotes],
    ['brief.summary', brief.Summary],
  ] as const;
  return (
    <dl className="grid gap-3">
      {decision && (decision.Outcome === 'ProceedToInterview' || decision.Outcome === 'Reject') && (
        <div>
          <dt className="text-sm font-medium">
            {t(
              ($) =>
                $[
                  decision.Outcome === 'Reject'
                    ? 'screening.Reject'
                    : 'screening.ProceedToInterview'
                ],
            )}
          </dt>
          <dd className="m-0 whitespace-pre-wrap text-sm">
            {typeof decision.Reason === 'string' ? decision.Reason : ''}
          </dd>
        </div>
      )}
      {rows
        .filter(([, value]) => typeof value === 'string' && value)
        .map(([key, value]) => (
          <div key={key}>
            <dt className="text-xs font-medium">{t(($) => $[key])}</dt>
            <dd className="m-0 text-sm wrap-break-word">
              {key === 'cases.cv' ||
              key === 'cases.screening' ||
              key === 'candidate.backgroundNotes' ? (
                <Markdown>{String(value)}</Markdown>
              ) : (
                <span className="whitespace-pre-wrap">{String(value)}</span>
              )}
            </dd>
          </div>
        ))}
      {warnings.length > 0 && (
        <div>
          <dt className="text-xs font-medium">{t(($) => $['brief.warnings'])}</dt>
          <dd className="m-0">
            <ul className="mt-2 grid list-disc gap-2 pl-5 text-sm">
              {warnings.map((warning, index) => (
                <li key={index}>
                  <span className="font-medium">
                    {t(($) => $[`brief.warningKind.${warning.kind}`])}
                  </span>
                  : {warning.message}
                </li>
              ))}
            </ul>
          </dd>
        </div>
      )}
    </dl>
  );
}

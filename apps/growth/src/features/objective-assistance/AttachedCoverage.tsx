import { useQuery } from '@tanstack/react-query';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { assistanceApi, type AssistanceScope } from './api';
import { CoverageReport } from './CoverageReport';

export function AttachedCoverage({
  organizationSlug,
  userId,
  objectiveSlug,
  scope,
  sourceVersion,
}: {
  organizationSlug: string;
  userId: string;
  objectiveSlug: string;
  sourceVersion: string;
  scope: AssistanceScope | { kind: 'shared'; personSlug: string };
}) {
  const { t } = useTranslation('objectiveAssistance');
  const query = useQuery({
    queryKey:
      scope.kind === 'shared'
        ? [
            'growth-shared',
            userId,
            organizationSlug,
            scope.personSlug,
            'assistance-results',
            objectiveSlug,
            sourceVersion,
          ]
        : scope.kind === 'assigned'
          ? [
              'growth-review',
              userId,
              organizationSlug,
              objectiveSlug,
              'assistance-results',
              sourceVersion,
            ]
          : ['growth-assistance-results', userId, organizationSlug, objectiveSlug, sourceVersion],
    queryFn: () => assistanceApi.results(organizationSlug, objectiveSlug, scope),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <section className="space-y-4" aria-label={t(($) => $.earlier)}>
      <h3 className="font-medium">{t(($) => $.earlier)}</h3>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(results) => (
          <div className="space-y-4">
            {!results.length && (
              <p className="text-sm text-muted-foreground">{t(($) => $.noReports)}</p>
            )}
            {results.map((result) => (
              <details key={result.id} className="rounded-lg border border-border p-4">
                <summary className="cursor-pointer text-sm font-medium">
                  {t(($) => $.coverage)} · {result.appliedBy.displayName} ·{' '}
                  {formatDateTime(result.appliedAt)}{' '}
                  {result.isOutdated && <Badge variant="outline">{t(($) => $.outdated)}</Badge>}
                </summary>
                <div className="mt-4 space-y-4">
                  <CoverageReport proposal={result.result} requirements={result.requirements} />
                  <details>
                    <summary className="cursor-pointer text-sm font-medium">
                      {t(($) => $.source)}
                    </summary>
                    <div className="mt-3 space-y-3 whitespace-pre-wrap text-sm">
                      <p>{result.source.scope.activities}</p>
                      <p>{result.source.scope.evidenceExpectations}</p>
                      <p>{result.source.description}</p>
                      {result.source.progress.map((entry) => (
                        <div
                          key={entry.key}
                          className="space-y-2 rounded-lg border border-border p-3"
                        >
                          <p>
                            {entry.recordedOn} · {entry.notes}
                          </p>
                          {entry.evidence.map((evidence, i) => (
                            <p key={i}>
                              {evidence.label} · {evidence.suppliedText}
                              {evidence.url && (
                                <span className="block break-all text-muted-foreground">
                                  {evidence.url}
                                </span>
                              )}
                            </p>
                          ))}
                        </div>
                      ))}
                    </div>
                  </details>
                </div>
              </details>
            ))}
          </div>
        )}
      </QueryContent>
    </section>
  );
}

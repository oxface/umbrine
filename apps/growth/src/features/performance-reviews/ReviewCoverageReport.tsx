import type { components } from '@umbrine/api-client/schema';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
type Schema = components['schemas'];
export function ReviewCoverageReport({
  report,
  source,
}: {
  report: Schema['ReviewCoverageProposal'];
  source: Schema['ReviewCoverageContext'];
}) {
  const { t } = useTranslation('performanceReviews');
  return (
    <div className="space-y-5">
      <p className="text-sm text-muted-foreground">{t(($) => $.coverageAdvisory)}</p>
      <p className="whitespace-pre-wrap">{report.summary}</p>
      <div className="flex flex-wrap gap-2">
        {(['Supported', 'Partial', 'Gap', 'Contradiction', 'NotEnoughInformation'] as const).map(
          (outcome) => (
            <Badge key={outcome} variant="outline">
              {t(($) => $[outcome])}:{' '}
              {report.items.filter((item) => item.outcome === outcome).length}
            </Badge>
          ),
        )}
      </div>
      <p className="text-sm text-muted-foreground">
        {t(($) => $.coverageDenominator, { count: source.requirements.length })}
      </p>
      {source.requirements.map((requirement) => {
        const item = report.items.find((x) => x.requirementKey === requirement.key);
        if (!item) return null;
        return (
          <section className="space-y-3 rounded-lg border border-border p-4" key={requirement.key}>
            <Badge variant={item.outcome === 'Supported' ? 'secondary' : 'outline'}>
              {t(($) => $[item.outcome])}
            </Badge>
            <h3 className="text-sm font-medium whitespace-pre-wrap">{requirement.description}</h3>
            <p className="text-sm whitespace-pre-wrap">{item.explanation}</p>
            {item.verificationQuestions.length > 0 && (
              <ul className="list-disc space-y-1 pl-5 text-sm">
                {item.verificationQuestions.map((q, i) => (
                  <li key={i}>{q}</li>
                ))}
              </ul>
            )}
            {item.evidenceKeys.length > 0 && (
              <details className="text-sm">
                <summary>{t(($) => $.supportingPassages)}</summary>
                <div className="mt-3 space-y-3">
                  {item.evidenceKeys.map((key) => (
                    <div key={key}>
                      <p className="font-medium">
                        {source.material.find((m) => m.key === key)?.label}
                      </p>
                      {report.citations
                        .filter((c) => c.evidenceKey === key)
                        .map((c, i) => (
                          <blockquote
                            className="mt-1 whitespace-pre-wrap border-l-2 border-border pl-3 text-muted-foreground"
                            key={i}
                          >
                            {c.quote}
                          </blockquote>
                        ))}
                    </div>
                  ))}
                </div>
              </details>
            )}
          </section>
        );
      })}
      {source.experience.length > 0 && (
        <section className="space-y-3">
          <h3>{t(($) => $.experienceChecks)}</h3>
          {source.experience.map((x) => {
            const comparable =
              x.activeMonthsPerXp != null && x.activeMonthsPerXp === x.confirmedActiveMonthsPerXp;
            const official = x.proposedXp ?? (comparable ? x.confirmedXp : null);
            const claimedEnough = Number(x.includedClaimedXp ?? 0) >= Number(x.requiredXp);
            return (
              <div
                className="space-y-1 rounded-lg border border-border p-3 text-sm"
                key={x.skillSlug}
              >
                <p className="font-medium">{x.skillName}</p>
                <p>
                  {t(($) => $.xpCoverageValues, {
                    required: x.requiredXp,
                    claimed: x.includedClaimedXp ?? '—',
                    proposed: x.proposedXp ?? '—',
                    confirmed: x.confirmedXp ?? '—',
                  })}
                </p>
                {x.activeMonthsPerXp == null ? (
                  <p>{t(($) => $.coverageNoPolicy)}</p>
                ) : Number(x.requiredXp) > 0 && Number(official ?? 0) < Number(x.requiredXp) ? (
                  <p>
                    {t(($) =>
                      claimedEnough
                        ? source.kind === 'SelfCoverage'
                          ? $.coverageXpAwaitingAssessment
                          : $.coverageXpNeedsSelection
                        : $.coverageXpShortfall,
                    )}
                  </p>
                ) : null}
                {x.confirmedXp != null && !comparable && (
                  <p>{t(($) => $.coverageDifferentPolicy)}</p>
                )}
              </div>
            );
          })}
        </section>
      )}
    </div>
  );
}

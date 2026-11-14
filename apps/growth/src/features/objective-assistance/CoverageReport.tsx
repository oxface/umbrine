import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { CoverageRequirement, Proposal } from './api';

export function CoverageReport({
  proposal,
  requirements,
}: {
  proposal: Proposal;
  requirements: CoverageRequirement[];
}) {
  const { t } = useTranslation('objectiveAssistance');
  return (
    <div className="space-y-4">
      {proposal.narrative && (
        <div className="space-y-2">
          <h4 className="text-sm font-medium">{t(($) => $.narrative)}</h4>
          <p className="whitespace-pre-wrap text-sm">{proposal.narrative}</p>
        </div>
      )}
      {!!proposal.coverage.length && (
        <>
          <p className="text-sm text-muted-foreground">{t(($) => $.coverageHelp)}</p>
          {proposal.coverage.map((item) => (
            <section
              key={item.requirementKey}
              className="space-y-3 rounded-lg border border-border p-4"
            >
              <Badge
                variant={
                  item.outcome === 'Supported'
                    ? 'secondary'
                    : item.outcome === 'Contradiction'
                      ? 'destructive'
                      : 'outline'
                }
              >
                {t(($) => $[item.outcome])}
              </Badge>
              <p className="whitespace-pre-wrap text-sm font-medium">
                {requirements.find((r) => r.key === item.requirementKey)?.description ??
                  item.requirementKey}
              </p>
              <p className="whitespace-pre-wrap text-sm">{item.explanation}</p>
              {!!item.evidenceKeys.length && (
                <p className="text-xs text-muted-foreground">
                  {t(($) => $.evidence)}: {item.evidenceKeys.join(', ')}
                </p>
              )}
              {!!item.verificationQuestions.length && (
                <div className="space-y-2">
                  <h5 className="text-sm font-medium">{t(($) => $.questions)}</h5>
                  <ul className="list-disc space-y-1 pl-5 text-sm">
                    {item.verificationQuestions.map((question, i) => (
                      <li key={i}>{question}</li>
                    ))}
                  </ul>
                </div>
              )}
            </section>
          ))}
        </>
      )}
    </div>
  );
}

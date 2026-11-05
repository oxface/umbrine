import { candidateBriefSourceLabel } from './candidate-brief-sources';
import { useTranslation } from '@umbrine/i18n';
import type { CandidateBrief, CandidateBriefContent } from './api';
import { useId } from 'react';
import { CandidateBriefWarningsSummary } from './CandidateBriefWarningsSummary';
export function CandidateBriefPreview({
  content,
  opening,
  context,
}: {
  content: CandidateBriefContent;
  opening: CandidateBrief['opening'];
  context: CandidateBrief['context'];
}) {
  const { t } = useTranslation('hiring');
  const id = useId();
  return (
    <div className="grid min-w-0 gap-4">
      <p className="m-0 text-sm whitespace-pre-wrap wrap-break-word">{content.summary}</p>
      <CandidateBriefWarningsSummary
        content={content}
        opening={opening}
        context={context}
        onOpenFinding={(slug) => {
          const element = document.getElementById(`${id}-${slug}`);
          element?.focus({ preventScroll: true });
          element?.scrollIntoView({ block: 'start', behavior: 'smooth' });
        }}
      />
      {content.findings.map((finding) => (
        <section
          key={finding.criterionSlug}
          id={`${id}-${finding.criterionSlug}`}
          tabIndex={-1}
          className="grid gap-3 rounded-lg border border-border p-4"
        >
          <h3 className="m-0 text-sm font-semibold">
            {opening.source.criteria.find((c) => c.criterionSlug === finding.criterionSlug)?.content
              .name ?? finding.criterionSlug}
          </h3>
          {finding.warnings.length > 0 && (
            <p className="m-0 text-xs text-muted-foreground">
              {t(($) => $['brief.warningCount'], { count: finding.warnings.length })}
            </p>
          )}
          <div>
            <p className="mb-1 text-xs font-medium">{t(($) => $['brief.evidence'])}</p>
            <p className="m-0 text-sm whitespace-pre-wrap wrap-break-word">
              {finding.evidence || t(($) => $['brief.noEvidence'])}
            </p>
          </div>
          <div>
            <p className="mb-1 text-xs font-medium">{t(($) => $['brief.verify'])}</p>
            <p className="m-0 text-sm whitespace-pre-wrap wrap-break-word">{finding.toVerify}</p>
          </div>
          <p className="m-0 text-xs text-muted-foreground">
            {finding.sourceKeys
              .map((key) => t(($) => $[candidateBriefSourceLabel(key)]))
              .join(' · ')}
          </p>
        </section>
      ))}
    </div>
  );
}

import { useTranslation } from '@umbrine/i18n';
import type { CandidateBrief, CandidateBriefContent } from './api';
export function CandidateBriefPreview({
  content,
  opening,
}: {
  content: CandidateBriefContent;
  opening: CandidateBrief['opening'];
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid min-w-0 gap-4">
      <p className="m-0 text-sm whitespace-pre-wrap wrap-break-word">{content.summary}</p>
      {content.findings.map((finding) => (
        <section
          key={finding.criterionSlug}
          className="grid gap-3 rounded-lg border border-border p-4"
        >
          <h3 className="m-0 text-sm font-semibold">
            {opening.source.criteria.find((c) => c.criterionSlug === finding.criterionSlug)?.content
              .name ?? finding.criterionSlug}
          </h3>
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
              .map((key) => t(($) => $[key === 'cv' ? 'cases.cv' : 'cases.screening']))
              .join(' · ')}
          </p>
        </section>
      ))}
    </div>
  );
}

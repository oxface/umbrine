import { useTranslation } from '@umbrine/i18n';
import type { AssessorEvidenceSummary } from '../assessor-capabilities/api';
import { useAssessorEvidenceLabel } from '../assessor-capabilities/useAssessorEvidenceLabel';

export function ReviewAssessorEvidence({ evidence }: { evidence: AssessorEvidenceSummary[] }) {
  const { t } = useTranslation('growth');
  const label = useAssessorEvidenceLabel();
  if (!evidence.length) return null;

  const captions = [...new Set(evidence.map(label))];
  return (
    <details className="mt-1 text-sm">
      <summary className="cursor-pointer text-primary">
        {t(($) => $.sharedAssessorEvidence, { count: captions.length })}
      </summary>
      <ul className="m-0 grid list-none gap-1 p-0 pt-2 text-xs text-muted-foreground">
        {captions.map((caption) => (
          <li key={caption} className="wrap-break-word">
            {caption}
          </li>
        ))}
      </ul>
    </details>
  );
}

import { useLocale, useTranslation } from '@umbrine/i18n';
import type { AssessorEvidenceSummary } from './api';

const sourceLabels = {
  ConfirmedSkill: 'evidenceConfirmedSkill',
  ConfirmedExperience: 'evidenceConfirmedExperience',
  PriorContribution: 'evidencePriorContribution',
} as const;

export function useAssessorEvidenceLabel() {
  const { t } = useTranslation('growth');
  const locale = useLocale();
  const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium' });
  return (evidence: AssessorEvidenceSummary) =>
    t(($) => $.evidenceSourceLabel, {
      source: t(($) => $[sourceLabels[evidence.kind]]),
      skill: evidence.skillName,
      revision: evidence.revision,
      date: date.format(new Date(evidence.recordedAt)),
    });
}

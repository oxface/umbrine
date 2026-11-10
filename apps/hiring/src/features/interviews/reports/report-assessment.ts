import type { components } from '@umbrine/api-client/schema';
type InterviewReportContent = components['schemas']['InterviewReportContent'];
type InterviewCriterion = components['schemas']['InterviewCriterion'];

export const overallRatings = ['StrongNo', 'No', 'Maybe', 'Yes', 'StrongYes'] as const;

/** Retained rubric order defines target comparisons; an unassessed area is never a failed level. */
export function reportConcerns(content: InterviewReportContent, criteria: InterviewCriterion[]) {
  return criteria.flatMap((criterion) => {
    const finding = content.findings.find((finding) => finding.criterionSlug === criterion.slug);
    const unassessed = finding?.levelKey == null;
    const targetIndex = criterion.content.levels.findIndex(
      (level) => level.key === criterion.targetLevelKey,
    );
    const assessedIndex = criterion.content.levels.findIndex(
      (level) => level.key === finding?.levelKey,
    );
    const belowTarget =
      !unassessed && targetIndex >= 0 && assessedIndex >= 0 && assessedIndex < targetIndex;
    const requirementGap = finding?.requirementGap?.trim() ?? '';
    return unassessed || belowTarget || requirementGap
      ? [{ criterion, unassessed, belowTarget, requirementGap }]
      : [];
  });
}

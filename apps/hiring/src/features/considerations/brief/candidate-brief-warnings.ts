import type { CandidateBrief, CandidateBriefContent, CandidateBriefWarningKind } from './api';

export const candidateBriefWarningKinds = [
  'MissingEvidence',
  'ReportedMismatch',
  'ConflictingSources',
] as const satisfies readonly CandidateBriefWarningKind[];

export function candidateBriefWarnings(
  content: CandidateBriefContent,
  opening: CandidateBrief['opening'],
) {
  const priorities = { High: 3, Normal: 2, Low: 1 };
  return content.findings
    .flatMap((finding) => {
      const priority = opening.draft.requirements.find(
        (r) => r.criterionSlug === finding.criterionSlug,
      )?.priority;
      const name =
        opening.source.criteria.find((c) => c.criterionSlug === finding.criterionSlug)?.content
          .name ?? finding.criterionSlug;
      return finding.warnings.map((warning, index) => ({
        warning,
        criterionSlug: finding.criterionSlug,
        name,
        priority,
        index,
      }));
    })
    .sort(
      (left, right) =>
        priorities[right.priority ?? 'Normal'] - priorities[left.priority ?? 'Normal'] ||
        left.name.localeCompare(right.name) ||
        left.index - right.index,
    );
}

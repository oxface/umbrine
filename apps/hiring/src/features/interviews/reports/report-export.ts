import { reportConcerns } from './report-assessment.ts';
import type { components } from '@umbrine/api-client/schema';
export type Completion = Pick<
  components['schemas']['InterviewReportCompletionDetail'],
  | 'id'
  | 'revision'
  | 'completedAt'
  | 'candidateName'
  | 'openingName'
  | 'content'
  | 'overallRating'
  | 'criteria'
> & { authorName?: string };
export type ReportExportLabels = {
  recommendation: string;
  rating: string;
  summary: string;
  level: string;
  unassessed: string;
  evidence: string;
  comment: string;
  gap: string;
  revision: string;
  completed: string;
  concerns: string;
  belowTarget: string;
};

/** Export only adopted assessment content, leaving private preparation and raw sources behind. */
export function assessmentSummaryText(report: Completion, labels: ReportExportLabels) {
  const warnings = reportConcerns(report.content, report.criteria).map(
    (concern) =>
      `- ${concern.criterion.content.name}: ${[concern.unassessed && labels.unassessed, concern.belowTarget && labels.belowTarget, concern.requirementGap].filter(Boolean).join('; ')}`,
  );
  const warningText = warnings.length ? `\n\n## ${labels.concerns}\n${warnings.join('\n')}` : '';
  return `# ${report.candidateName}\n${report.openingName}\n${report.authorName ? `${report.authorName}\n` : ''}${labels.revision} · ${labels.completed}\n\n${labels.recommendation}: ${labels.rating}\n\n## ${labels.summary}\n${report.content.summary}${warningText}`;
}
export function assessmentText(report: Completion, labels: ReportExportLabels) {
  return [
    assessmentSummaryText(report, labels),
    ...report.content.findings.map((finding) => {
      const criterion = report.criteria.find(
        (criterion) => criterion.slug === finding.criterionSlug,
      );
      const level =
        criterion?.content.levels.find((level) => level.key === finding.levelKey)?.label ??
        labels.unassessed;
      return [
        `## ${criterion?.content.name ?? finding.criterionSlug}`,
        `${labels.level}: ${level}`,
        finding.evidence && `### ${labels.evidence}\n${finding.evidence}`,
        finding.comment && `### ${labels.comment}\n${finding.comment}`,
        finding.requirementGap && `### ${labels.gap}\n${finding.requirementGap}`,
      ]
        .filter(Boolean)
        .join('\n\n');
    }),
  ].join('\n\n');
}

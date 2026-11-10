import type { components } from '@umbrine/api-client/schema';
type CandidateBrief = components['schemas']['CandidateBriefDetail'];

type ReferenceLabels = { summary: string; evidence: string; verify: string; warnings: string };

/** Only reviewed brief fields enter the shareable snapshot; raw CV/screening and chat are excluded. */
export function interviewReferenceFromBrief(
  brief: Pick<CandidateBrief, 'content' | 'opening'>,
  selection: { summary: boolean; criterionSlugs: readonly string[] },
  labels: ReferenceLabels,
) {
  const parts: string[] = [];
  if (selection.summary && brief.content.summary.trim())
    parts.push(`## ${labels.summary}\n\n${brief.content.summary}`);
  for (const finding of brief.content.findings) {
    if (!selection.criterionSlugs.includes(finding.criterionSlug)) continue;
    const name =
      brief.opening.source.criteria.find(
        (criterion) => criterion.criterionSlug === finding.criterionSlug,
      )?.content.name ?? finding.criterionSlug;
    const content = [
      `## ${name}`,
      finding.evidence.trim() ? `**${labels.evidence}**\n\n${finding.evidence}` : '',
      finding.toVerify.trim() ? `**${labels.verify}**\n\n${finding.toVerify}` : '',
      finding.warnings.length
        ? `**${labels.warnings}**\n\n${finding.warnings.map((warning) => `- ${warning.message}`).join('\n')}`
        : '',
    ].filter(Boolean);
    parts.push(content.join('\n\n'));
  }
  return parts.join('\n\n');
}

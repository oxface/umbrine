import type { components } from '@umbrine/api-client/schema';
type InterviewPreparation = components['schemas']['InterviewPreparationDetail'];

/** Uses only reusable blueprint/pool data. Candidate sources and delivery notes must never enter shared authoring. */
export function preparationMaterialSettings(
  record: InterviewPreparation,
  sectionKey: string,
  criterionSlug: string,
) {
  const section = record.blueprint.content.sections.find((x) => x.key === sectionKey);
  const criterion = record.pool.coverage.find((x) => x.criterionSlug === criterionSlug);
  if (!section?.criterionSlugs.includes(criterionSlug) || !criterion) return undefined;
  const contexts = record.pool.members
    .filter((x) => x.isActive)
    .flatMap((x) =>
      x.expertise.criteria
        .filter((x) => x.qualification.criterionSlug === criterionSlug && !x.needsReview)
        .map((x) => x.qualification.technologyContext?.trim())
        .filter((x): x is string => !!x),
    );
  return {
    revision: String(criterion.revision),
    count: '3',
    kind: 'Question' as const,
    technologyContext: [...new Set(contexts)].join('\n'),
    notes: [
      `Prepare reusable interview material for ${criterion.name}, revision ${criterion.revision}.`,
      criterion.targetLevel ? `Target assessment level: ${criterion.targetLevel}.` : '',
      `Section: ${section.title}. Objective: ${section.objective}.`,
      `The section has ${section.minutes} minutes shared across ${section.criterionSlugs.length} criteria. This is not a per-question budget. Include realistic estimated times.`,
      'Review existing material and avoid equivalent questions. New material remains a draft until individually reviewed and published.',
    ]
      .filter(Boolean)
      .join('\n'),
  };
}
export type PreparationMaterialSettings = NonNullable<
  ReturnType<typeof preparationMaterialSettings>
>;

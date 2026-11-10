import type { components } from '@umbrine/api-client/schema';
type InterviewEvidence = components['schemas']['InterviewEvidence'];
type InterviewSession = components['schemas']['InterviewSessionDetail'];

export type InterviewFocus = { sectionKey: string; materialSlug: string | null };
export type InterviewAgendaEntry = {
  key: string;
  focus: InterviewFocus;
  section: InterviewSession['sections'][number];
  material?: InterviewSession['sections'][number]['materials'][number];
};

export function interviewFocusKey(focus: InterviewFocus) {
  return JSON.stringify([focus.sectionKey, focus.materialSlug]);
}

export function interviewAgenda(session: InterviewSession): InterviewAgendaEntry[] {
  return session.sections.flatMap((section) => [
    {
      key: interviewFocusKey({ sectionKey: section.key, materialSlug: null }),
      focus: { sectionKey: section.key, materialSlug: null },
      section,
    },
    ...section.materials.map((material) => ({
      key: interviewFocusKey({ sectionKey: section.key, materialSlug: material.slug }),
      focus: { sectionKey: section.key, materialSlug: material.slug },
      section,
      material,
    })),
  ]);
}

export function notesForInterviewFocus(
  evidence: readonly InterviewEvidence[],
  focus: InterviewFocus | null,
) {
  return evidence.filter(
    (note) =>
      note.sectionKey === (focus?.sectionKey ?? null) &&
      note.materialSlug === (focus?.materialSlug ?? null),
  );
}

export function newInterviewObservation(
  session: InterviewSession,
  focus: InterviewFocus | null,
  text: string,
  id: string,
): InterviewEvidence {
  const section = session.sections.find((item) => item.key === focus?.sectionKey);
  const material = section?.materials.find((item) => item.slug === focus?.materialSlug);
  const criteria = material
    ? material.content.criteria.map((item) => item.criterionSlug)
    : (section?.criterionSlugs ?? []);
  return {
    id,
    sectionKey: focus?.sectionKey ?? null,
    materialSlug: focus?.materialSlug ?? null,
    // Multi-criterion discussion is not automatically attributed to one arbitrarily chosen skill.
    criterionSlug: criteria.length === 1 ? criteria[0]! : null,
    text,
  };
}

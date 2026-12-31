import type { Review } from './api';

type Skill = Review['preparation']['skills'][number];

/** Assignment and scope fields the coordination panel edits as whole lists. */
export type CoordinationValues = {
  consolidatorUserId: string;
  approverUserId: string;
  coordinatorUserIds: string[];
  skills: Skill[];
};

export function coordinationValues(review: Review): CoordinationValues {
  return {
    consolidatorUserId: review.preparation.consolidatorUserId ?? '',
    approverUserId: review.preparation.approverUserId ?? '',
    coordinatorUserIds: [...review.preparation.coordinatorUserIds],
    skills: [...review.preparation.skills],
  };
}

const sameSkill = (left: Skill, right: Skill) =>
  left.skillSlug === right.skillSlug &&
  String(left.revision) === String(right.revision) &&
  left.targetLevelKey === right.targetLevelKey &&
  left.pointKeys.length === right.pointKeys.length &&
  left.pointKeys.every((key, index) => key === right.pointKeys[index]);

/** Whether the panel's assignment or scope fields differ from the review snapshot it opened. */
export function coordinationChanged(values: CoordinationValues, base: Review) {
  const opened = coordinationValues(base);
  const coordinators = new Set(values.coordinatorUserIds);
  return (
    values.consolidatorUserId !== opened.consolidatorUserId ||
    values.approverUserId !== opened.approverUserId ||
    coordinators.size !== opened.coordinatorUserIds.length ||
    opened.coordinatorUserIds.some((id) => !coordinators.has(id)) ||
    values.skills.length !== opened.skills.length ||
    values.skills.some((skill, index) => !sameSkill(skill, opened.skills[index]))
  );
}

/** Whether a newer review arrived after the panel opened its snapshot. */
export const reviewAdvanced = (review: Review, base: Review) =>
  BigInt(review.version) > BigInt(base.version);

/** Operation fields the panel keeps across a reload of the review it edits. */
export type CoordinationOperation = {
  reason: string;
  stageKey: string;
  userId: string;
  participantId: string;
  required: boolean;
};

/** Panel values for a review snapshot, keeping a typed reason and still-valid operation choices. */
export function coordinationForm(
  review: Review,
  kept?: CoordinationOperation,
): CoordinationOperation & CoordinationValues {
  const participantActive = review.participants.some(
    (participant) => participant.isActive && participant.id === kept?.participantId,
  );
  return {
    reason: kept?.reason ?? '',
    stageKey: kept?.stageKey ?? '',
    userId: kept?.userId ?? '',
    participantId: participantActive && kept ? kept.participantId : '',
    required: kept?.required ?? true,
    ...coordinationValues(review),
  };
}

import type { components } from '@umbrine/api-client/schema';

type InboxRecord = components['schemas']['EmployeeInboxItem'];
type InboxAction = InboxRecord['action'];
type ItemSummary = Pick<InboxRecord, 'id' | 'title' | 'displayName'>;

export type LeaveInboxItem = ItemSummary & {
  kind: 'leave';
  action: Extract<InboxAction, 'ApproveLeave' | 'RespondToLeaveCoverage'>;
  leave: NonNullable<InboxRecord['leave']>;
};

export type ObjectiveInboxItem = ItemSummary & {
  kind: 'objective';
  action: Extract<
    InboxAction,
    'ReviewAgreement' | 'ReviewClaim' | 'ReviseClaim' | 'ReviewObjectiveCancellation'
  >;
  objectiveSlug: string;
};

export type AssessmentInboxItem = ItemSummary & {
  kind: 'assessment';
  action: 'AssessPerformance';
  assessment: NonNullable<InboxRecord['assessment']>;
};

export type ReviewPreparationInboxItem = ItemSummary & {
  kind: 'review-preparation';
  action: 'PreparePerformanceReview';
  preparation: NonNullable<InboxRecord['preparation']>;
};

export type ExpertInboxItem = ItemSummary & {
  kind: 'expert';
  action: 'AnswerExpertRequest';
  expert: NonNullable<InboxRecord['expert']>;
};

export type ChecklistInboxItem = ItemSummary & {
  kind: 'checklist';
  action: Extract<InboxAction, 'CompleteOnboardingActivity' | 'CompleteOffboardingActivity'>;
  process: 'onboarding' | 'offboarding';
  checklist: NonNullable<InboxRecord['onboarding']>;
};

export type InboxItem =
  | ExpertInboxItem
  | ChecklistInboxItem
  | LeaveInboxItem
  | ObjectiveInboxItem
  | AssessmentInboxItem
  | ReviewPreparationInboxItem
  | (ItemSummary & { kind: 'unavailable'; action: InboxAction });

export function toInboxItem(record: InboxRecord): InboxItem {
  const {
    id,
    title,
    displayName,
    action,
    leave,
    assessment,
    preparation,
    objectiveSlug,
    expert,
    onboarding,
    offboarding,
  } = record;
  const summary = { id, title, displayName };
  switch (action) {
    case 'AnswerExpertRequest':
      if (expert) return { ...summary, kind: 'expert', action, expert };
      break;
    case 'CompleteOnboardingActivity':
      if (onboarding) {
        return {
          ...summary,
          kind: 'checklist',
          action,
          process: 'onboarding',
          checklist: onboarding,
        };
      }

      break;
    case 'CompleteOffboardingActivity':
      if (offboarding) {
        return {
          ...summary,
          kind: 'checklist',
          action,
          process: 'offboarding',
          checklist: offboarding,
        };
      }

      break;
    case 'ApproveLeave':
    case 'RespondToLeaveCoverage':
      if (leave) return { ...summary, kind: 'leave', action, leave };
      break;
    case 'ReviewObjectiveCancellation':
    case 'ReviewAgreement':
    case 'ReviewClaim':
    case 'ReviseClaim':
      if (objectiveSlug) return { ...summary, kind: 'objective', action, objectiveSlug };
      break;
    case 'PreparePerformanceReview':
      if (preparation) return { ...summary, kind: 'review-preparation', action, preparation };
      break;
    case 'AssessPerformance':
      if (assessment) return { ...summary, kind: 'assessment', action, assessment };
      break;
  }

  return { ...summary, kind: 'unavailable', action };
}

export function inboxTaskKey(item: InboxItem) {
  return `${item.id}:${item.action}`;
}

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
  action: Extract<InboxAction, 'ReviewAgreement' | 'ReviewClaim' | 'ReviseClaim'>;
  objectiveSlug: string;
};

export type AssessmentInboxItem = ItemSummary & {
  kind: 'assessment';
  action: 'AssessPerformance';
  assessment: NonNullable<InboxRecord['assessment']>;
};

export type ExpertInboxItem = ItemSummary & {
  kind: 'expert';
  action: 'AnswerExpertRequest';
  expert: NonNullable<InboxRecord['expert']>;
};

export type InboxItem =
  | ExpertInboxItem
  | LeaveInboxItem
  | ObjectiveInboxItem
  | AssessmentInboxItem
  | (ItemSummary & { kind: 'unavailable'; action: InboxAction });

export function toInboxItem(record: InboxRecord): InboxItem {
  const { id, title, displayName, action, leave, assessment, objectiveSlug, expert } = record;
  const summary = { id, title, displayName };
  switch (action) {
    case 'AnswerExpertRequest':
      if (expert) return { ...summary, kind: 'expert', action, expert };
      break;
    case 'ApproveLeave':
    case 'RespondToLeaveCoverage':
      if (leave) return { ...summary, kind: 'leave', action, leave };
      break;
    case 'ReviewAgreement':
    case 'ReviewClaim':
    case 'ReviseClaim':
      if (objectiveSlug) return { ...summary, kind: 'objective', action, objectiveSlug };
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

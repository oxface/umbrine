export type ChecklistInboxFocus = { process: 'onboarding' | 'offboarding'; activityId: string };

export function checklistInboxLink(organizationSlug: string, focus: ChecklistInboxFocus) {
  const search = new URLSearchParams({ checklist: focus.process, activity: focus.activityId });
  return `/organizations/${encodeURIComponent(organizationSlug)}/inbox?${search}`;
}

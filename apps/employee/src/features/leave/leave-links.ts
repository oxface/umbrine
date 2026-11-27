export type LeaveFocus = { id: string; view: 'approval' | 'coverage' | 'own' | 'cancelled' };

export function leaveLink(organizationSlug: string, focus: LeaveFocus) {
  const search = new URLSearchParams({ absence: focus.id, view: focus.view });
  return `/organizations/${encodeURIComponent(organizationSlug)}/leave?${search}`;
}

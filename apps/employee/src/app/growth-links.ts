const growthOrigin = (import.meta.env.VITE_GROWTH_ORIGIN as string | undefined)?.replace(
  /\/+$/,
  '',
);

export function growthOrganizationPath(organizationSlug: string) {
  return `${growthOrigin ?? ''}/organizations/${encodeURIComponent(organizationSlug)}`;
}

export function reviewScheduleLink(organizationSlug: string, personSlug: string) {
  const search = new URLSearchParams({ section: 'schedule', person: personSlug });
  return `${growthOrganizationPath(organizationSlug)}/performance-reviews?${search}`;
}

export function reviewAssessmentLink(
  organizationSlug: string,
  reviewId: string,
  participantId: string,
) {
  const search = new URLSearchParams({ participantId });
  return `${growthOrganizationPath(organizationSlug)}/performance-reviews/${reviewId}?${search}`;
}

export function reviewResultLink(organizationSlug: string, reviewId: string) {
  return `${growthOrganizationPath(organizationSlug)}/performance-reviews/${reviewId}?section=result`;
}

export function assignedReviewRequestsLink(organizationSlug: string) {
  return `${growthOrganizationPath(organizationSlug)}/performance-reviews?section=requests`;
}

export function growthObjectiveLink(organizationSlug: string, objectiveSlug: string, own = false) {
  const path = `${growthOrganizationPath(organizationSlug)}/reviews/${encodeURIComponent(objectiveSlug)}`;
  return own ? `${path}?own=true` : path;
}

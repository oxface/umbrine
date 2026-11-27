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

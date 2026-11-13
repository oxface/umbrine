import { Navigate } from '@tanstack/react-router';
export function ObjectiveView({
  organizationSlug,
  objectiveSlug,
}: {
  organizationSlug: string;
  objectiveSlug: string;
}) {
  return (
    <Navigate
      to="/organizations/$organizationSlug/roadmap"
      params={{ organizationSlug }}
      search={{ objective: objectiveSlug }}
      replace
    />
  );
}

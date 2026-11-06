import { createFileRoute, Outlet } from '@tanstack/react-router';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interview-content/$itemSlug',
)({
  validateSearch: (search: Record<string, unknown>): { fromCriterion?: string } => ({
    fromCriterion:
      typeof search.fromCriterion === 'string' && /^[a-z0-9-]{1,100}$/.test(search.fromCriterion)
        ? search.fromCriterion
        : undefined,
  }),
  component: Outlet,
});

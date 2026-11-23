import { createFileRoute, redirect } from '@tanstack/react-router';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/handbook/pages/',
)({
  beforeLoad: ({ params }) => {
    throw redirect({
      to: '/organizations/$organizationSlug/handbook/calendar',
      params,
      replace: true,
    });
  },
});

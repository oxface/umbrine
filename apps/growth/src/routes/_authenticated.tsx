import { createFileRoute, Outlet } from '@tanstack/react-router';
import { requireCustomerSession } from '@umbrine/auth/router';

export const Route = createFileRoute('/_authenticated')({
  beforeLoad: ({ context, location, preload }) =>
    requireCustomerSession(context.queryClient, location.href, preload),
  component: Outlet,
});

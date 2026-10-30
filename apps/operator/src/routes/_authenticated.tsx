import { createFileRoute, Outlet } from '@tanstack/react-router';
import { requireStaffSession } from '@umbrine/auth/router';

export const Route = createFileRoute('/_authenticated')({
  beforeLoad: ({ context, location, preload }) =>
    requireStaffSession(context.queryClient, location.href, preload),
  component: Outlet,
});

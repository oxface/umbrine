import { createFileRoute, Outlet } from '@tanstack/react-router';
import { HandbookLayout } from '@/features/handbook/HandbookLayout';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/handbook')({
  component: Handbook,
});

function Handbook() {
  const { organizationSlug } = Route.useParams();
  return (
    <HandbookLayout key={organizationSlug} organizationSlug={organizationSlug}>
      <Outlet />
    </HandbookLayout>
  );
}

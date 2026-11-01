import { createFileRoute } from '@tanstack/react-router';
import { OpeningsView } from '@/features/openings/library/OpeningsView';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/openings/')({
  component: RouteComponent,
});
function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <OpeningsView key={organizationSlug} organizationSlug={organizationSlug} />;
}

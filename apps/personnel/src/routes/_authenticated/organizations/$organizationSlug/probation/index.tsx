import { createFileRoute } from '@tanstack/react-router';
import { ProbationList } from '@/features/probation/ProbationList';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/probation/')({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  return <ProbationList key={organizationSlug} organizationSlug={organizationSlug} />;
}

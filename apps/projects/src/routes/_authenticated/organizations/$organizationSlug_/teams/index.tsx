import { createFileRoute } from '@tanstack/react-router';
import { TeamsView } from '@/features/teams/TeamsView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug_/teams/')({
  component: Teams,
});

function Teams() {
  const { organizationSlug } = Route.useParams();
  return <TeamsView key={organizationSlug} organizationSlug={organizationSlug} />;
}

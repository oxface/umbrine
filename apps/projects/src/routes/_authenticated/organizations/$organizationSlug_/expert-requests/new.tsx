import { createFileRoute } from '@tanstack/react-router';
import { NewExpertRequest } from '@/features/experts/NewExpertRequest';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/expert-requests/new',
)({
  component: ExpertRequestEditor,
});

function ExpertRequestEditor() {
  const { organizationSlug } = Route.useParams();
  return <NewExpertRequest key={organizationSlug} organizationSlug={organizationSlug} />;
}

import { createFileRoute } from '@tanstack/react-router';
import { HandbookAuthoringLibrary } from '@/features/handbook/HandbookAuthoringLibrary';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/handbook/pages/',
)({
  component: HandbookAuthoring,
});

function HandbookAuthoring() {
  const { organizationSlug } = Route.useParams();
  return <HandbookAuthoringLibrary key={organizationSlug} organizationSlug={organizationSlug} />;
}

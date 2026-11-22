import { createFileRoute } from '@tanstack/react-router';
import { HandbookReader } from '@/features/handbook/HandbookReader';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/handbook/pages/',
)({
  component: HandbookPages,
});

function HandbookPages() {
  const { organizationSlug } = Route.useParams();
  return <HandbookReader key={organizationSlug} organizationSlug={organizationSlug} />;
}

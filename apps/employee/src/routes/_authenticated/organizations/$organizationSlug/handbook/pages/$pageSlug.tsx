import { createFileRoute } from '@tanstack/react-router';
import { HandbookReader } from '@/features/handbook/HandbookReader';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/handbook/pages/$pageSlug',
)({
  component: HandbookPage,
});

function HandbookPage() {
  const { organizationSlug, pageSlug } = Route.useParams();
  return (
    <HandbookReader
      key={organizationSlug}
      organizationSlug={organizationSlug}
      pageSlug={pageSlug}
    />
  );
}

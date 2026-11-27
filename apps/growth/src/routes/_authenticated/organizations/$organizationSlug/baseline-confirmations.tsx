import { createFileRoute } from '@tanstack/react-router';
import { BaselineConfirmationQueue } from '@/features/assessment-history/BaselineConfirmationQueue';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/baseline-confirmations',
)({ component: Page });

function Page() {
  const { organizationSlug } = Route.useParams();
  return <BaselineConfirmationQueue key={organizationSlug} organizationSlug={organizationSlug} />;
}

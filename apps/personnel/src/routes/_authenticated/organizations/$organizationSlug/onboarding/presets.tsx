import { createFileRoute } from '@tanstack/react-router';
import { OnboardingPresets } from '@/features/onboarding/OnboardingPresets';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/onboarding/presets',
)({ component: Page });

function Page() {
  const { organizationSlug } = Route.useParams();
  return <OnboardingPresets organizationSlug={organizationSlug} />;
}

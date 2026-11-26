import { createFileRoute } from '@tanstack/react-router';
import { ChecklistPresets } from '@/features/checklists/ChecklistPresets';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/onboarding/presets',
)({ component: Page });

function Page() {
  const { organizationSlug } = Route.useParams();
  return <ChecklistPresets organizationSlug={organizationSlug} />;
}

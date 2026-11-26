import { createFileRoute } from '@tanstack/react-router';
import { TechnologyExperienceView } from '@/features/technology/TechnologyExperienceView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/technology-experience',
)({
  component: TechnologyExperiencePage,
});

function TechnologyExperiencePage() {
  const { organizationSlug } = Route.useParams();
  return <TechnologyExperienceView key={organizationSlug} organizationSlug={organizationSlug} />;
}

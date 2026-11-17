import { createFileRoute } from '@tanstack/react-router';
import { ExperienceDetailView } from '@/features/experience/ExperienceDetailView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/experience/$experienceId',
)({
  validateSearch: (search: Record<string, unknown>): { person?: string } => ({
    person: typeof search.person === 'string' ? search.person : undefined,
  }),
  component: Page,
});
function Page() {
  const { organizationSlug, experienceId } = Route.useParams();
  const { person } = Route.useSearch();
  return (
    <ExperienceDetailView
      organizationSlug={organizationSlug}
      experienceId={experienceId}
      personSlug={person}
    />
  );
}

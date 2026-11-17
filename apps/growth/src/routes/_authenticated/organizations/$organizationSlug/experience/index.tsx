import { createFileRoute } from '@tanstack/react-router';
import { ExperienceListView } from '@/features/experience/ExperienceListView';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/experience/')(
  {
    validateSearch: (search: Record<string, unknown>): { person?: string } => ({
      person: typeof search.person === 'string' ? search.person : undefined,
    }),
    component: Page,
  },
);
function Page() {
  const { organizationSlug } = Route.useParams();
  const { person } = Route.useSearch();
  return <ExperienceListView organizationSlug={organizationSlug} personSlug={person} />;
}

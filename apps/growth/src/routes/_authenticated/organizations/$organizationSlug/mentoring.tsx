import { createFileRoute } from '@tanstack/react-router';
import { MentoringView } from '@/features/mentoring/MentoringView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/mentoring')({
  validateSearch: (search: Record<string, unknown>): { person?: string } => ({
    person: typeof search.person === 'string' ? search.person : undefined,
  }),
  component: RouteComponent,
});
function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  const { person } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <MentoringView
      organizationSlug={organizationSlug}
      personSlug={person}
      onSelect={(person) => {
        void navigate({ search: { person } });
      }}
    />
  );
}

import { createFileRoute } from '@tanstack/react-router';
import {
  PerformanceReviewsWorkspace,
  type ReviewSection,
} from '@/features/performance-reviews/PerformanceReviewsWorkspace';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/performance-reviews/',
)({
  validateSearch: (
    search: Record<string, unknown>,
  ): { section?: ReviewSection; person?: string } => ({
    section:
      search.section === 'requests' || search.section === 'schedule' ? search.section : undefined,
    person:
      search.section === 'schedule' && typeof search.person === 'string'
        ? search.person
        : undefined,
  }),
  component: Page,
});

function Page() {
  const { organizationSlug } = Route.useParams();
  const { section = 'reviews', person } = Route.useSearch();
  const navigate = Route.useNavigate();

  return (
    <PerformanceReviewsWorkspace
      key={organizationSlug}
      organizationSlug={organizationSlug}
      section={section}
      personSlug={person}
      onSection={(value) => {
        void navigate({ search: { section: value === 'reviews' ? undefined : value } });
      }}
      onPerson={(personSlug) => {
        void navigate({ search: { section: 'schedule', person: personSlug } });
      }}
    />
  );
}

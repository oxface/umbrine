import { createFileRoute } from '@tanstack/react-router';
import { ProjectReviewsView } from '@/features/reviews/ProjectReviewsView';
import { readProjectReviewLocation } from '@/features/reviews/project-review-location';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug_/reviews')({
  validateSearch: readProjectReviewLocation,
  component: ProjectReviewsPage,
});

function ProjectReviewsPage() {
  const { organizationSlug } = Route.useParams();
  const location = Route.useSearch();
  const navigate = Route.useNavigate();

  return (
    <ProjectReviewsView
      key={organizationSlug}
      organizationSlug={organizationSlug}
      location={location}
      onLocationChange={(change) =>
        void navigate({ search: (current) => ({ ...current, ...change }), resetScroll: false })
      }
    />
  );
}

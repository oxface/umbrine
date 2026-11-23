import { createFileRoute } from '@tanstack/react-router';
import { isReportingMonth } from '@umbrine/time-reporting-work';
import { ProjectReviewsView } from '@/features/reviews/ProjectReviewsView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug_/reviews')({
  validateSearch: (search: Record<string, unknown>): { month?: string } =>
    isReportingMonth(search.month) ? { month: search.month } : {},
  component: ProjectReviewsPage,
});

function ProjectReviewsPage() {
  const { organizationSlug } = Route.useParams();
  const { month } = Route.useSearch();
  const navigate = Route.useNavigate();

  return (
    <ProjectReviewsView
      key={organizationSlug}
      organizationSlug={organizationSlug}
      requestedMonth={month}
      onMonthChange={(next) => void navigate({ search: { month: next }, resetScroll: false })}
    />
  );
}

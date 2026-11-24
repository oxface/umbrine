import { createFileRoute, redirect } from '@tanstack/react-router';
import { isReportingMonth } from '@umbrine/time-reporting-work';
import { TimeReportingView } from '@/features/time-reporting/TimeReportingView';

type TimeReportingSearch = {
  month?: string;
  view?: 'reviews';
};

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/time-reporting',
)({
  validateSearch: (search: Record<string, unknown>): TimeReportingSearch => ({
    ...(isReportingMonth(search.month) ? { month: search.month } : {}),
    ...(search.view === 'reviews' ? { view: search.view } : {}),
  }),
  beforeLoad: ({ preload, search, params: { organizationSlug } }) => {
    const projectsOrigin = import.meta.env.VITE_PROJECTS_ORIGIN;
    if (preload || search.view !== 'reviews' || !projectsOrigin) return;

    const destination = new URL(
      `/organizations/${encodeURIComponent(organizationSlug)}/reviews`,
      projectsOrigin,
    );
    if (search.month) destination.searchParams.set('month', search.month);
    destination.searchParams.set('tab', 'entries');

    throw redirect({ href: destination.href, reloadDocument: true, replace: true });
  },
  component: TimeReportingPage,
});

function TimeReportingPage() {
  const { organizationSlug } = Route.useParams();
  const { month } = Route.useSearch();
  const navigate = Route.useNavigate();

  return (
    <TimeReportingView
      key={organizationSlug}
      organizationSlug={organizationSlug}
      requestedMonth={month}
      onMonthChange={(next) => void navigate({ search: { month: next }, resetScroll: false })}
    />
  );
}

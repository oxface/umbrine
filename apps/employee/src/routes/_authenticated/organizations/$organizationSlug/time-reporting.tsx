import { createFileRoute, redirect } from '@tanstack/react-router';
import { isReportingMonth, isWorkDate } from '@umbrine/time-reporting-work';
import { TimeReportingView } from '@/features/time-reporting/TimeReportingView';

type TimeReportingSearch = {
  month?: string;
  view?: 'reviews';
  section?: 'assignment-requests' | 'overtime';
  day?: string;
};

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/time-reporting',
)({
  validateSearch: (search: Record<string, unknown>): TimeReportingSearch => ({
    ...(isReportingMonth(search.month) ? { month: search.month } : {}),
    ...(typeof search.day === 'string' && isWorkDate(search.day) ? { day: search.day } : {}),
    ...(search.view === 'reviews' ? { view: search.view } : {}),
    ...(search.section === 'assignment-requests' || search.section === 'overtime'
      ? { section: search.section }
      : {}),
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
  const { month, section, day } = Route.useSearch();
  const navigate = Route.useNavigate();

  return (
    <TimeReportingView
      key={organizationSlug}
      organizationSlug={organizationSlug}
      requestedMonth={month}
      section={section}
      onSectionChange={(next) =>
        void navigate({
          search: {
            month,
            section: next === 'assignment-requests' || next === 'overtime' ? next : undefined,
            day: next === 'overtime' ? day : undefined,
          },
          resetScroll: false,
        })
      }
      requestedDay={day}
      onMonthChange={(next) =>
        void navigate({ search: { month: next, section }, resetScroll: false })
      }
    />
  );
}

import { createFileRoute } from '@tanstack/react-router';
import { YearCalendarView } from '@/features/handbook/calendar/YearCalendarView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/handbook/calendar',
)({
  validateSearch: (search: Record<string, unknown>): { year?: number } =>
    typeof search.year === 'number' && Number.isInteger(search.year) ? { year: search.year } : {},
  component: WorkingCalendarPage,
});

function WorkingCalendarPage() {
  const { organizationSlug } = Route.useParams();
  const { year } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <YearCalendarView
      key={organizationSlug}
      organizationSlug={organizationSlug}
      requestedYear={year}
      onYearSelect={(selected) => void navigate({ search: { year: selected }, resetScroll: false })}
    />
  );
}

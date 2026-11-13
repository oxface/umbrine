import { createFileRoute } from '@tanstack/react-router';
import { InterviewReportView } from '@/features/interviews/reports/InterviewReportView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interviews/$interviewSlug/report',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: string } => ({
    tab: ['draft', 'published', 'history'].includes(String(search.tab))
      ? String(search.tab)
      : undefined,
  }),
  component: Page,
});
function Page() {
  const params = Route.useParams();
  const { tab } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <InterviewReportView
      key={JSON.stringify(params)}
      {...params}
      sections={{
        value: tab ?? 'draft',
        onValueChange: (tab) => {
          void navigate({ ignoreBlocker: true, search: (previous) => ({ ...previous, tab }) });
        },
      }}
    />
  );
}

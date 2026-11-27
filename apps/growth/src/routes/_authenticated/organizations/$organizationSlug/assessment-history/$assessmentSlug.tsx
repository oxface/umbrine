import { createFileRoute } from '@tanstack/react-router';
import {
  AssessmentDetailView,
  type AssessmentTab,
} from '@/features/assessment-history/AssessmentDetailView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/assessment-history/$assessmentSlug',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: AssessmentTab; skill?: string } => ({
    tab: ['overview', 'skills', 'conclusions', 'baseline', 'history'].includes(String(search.tab))
      ? (search.tab as AssessmentTab)
      : undefined,
    skill: typeof search.skill === 'string' ? search.skill : undefined,
  }),
  component: Page,
});
function Page() {
  const { organizationSlug, assessmentSlug } = Route.useParams();
  const search = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <AssessmentDetailView
      organizationSlug={organizationSlug}
      assessmentSlug={assessmentSlug}
      tab={search.tab}
      selectedSkill={search.skill}
      onTabChange={(tab) => {
        void navigate({
          ignoreBlocker: true,
          search: (previous) => ({
            ...previous,
            tab,
            skill: tab === 'skills' ? previous.skill : undefined,
          }),
        });
      }}
      onSelectSkill={(skill) => {
        void navigate({
          ignoreBlocker: true,
          search: (previous) => ({ ...previous, tab: 'skills', skill }),
        });
      }}
    />
  );
}

import { createFileRoute } from '@tanstack/react-router';
import { CriterionInterviewContentView } from '@/features/interview-content/library/CriterionInterviewContentView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interview-content/criteria/$criterionSlug',
)({
  validateSearch: (
    search: Record<string, unknown>,
  ): { fromCase?: string; sectionKey?: string } => ({
    fromCase:
      typeof search.fromCase === 'string' && /^case-[a-z0-9-]{1,90}$/.test(search.fromCase)
        ? search.fromCase
        : undefined,
    sectionKey:
      typeof search.sectionKey === 'string' &&
      search.sectionKey.trim().length > 0 &&
      search.sectionKey.length <= 100
        ? search.sectionKey
        : undefined,
  }),
  component: View,
});
function View() {
  const { organizationSlug, criterionSlug } = Route.useParams();
  const { fromCase, sectionKey } = Route.useSearch();
  return (
    <CriterionInterviewContentView
      key={`${organizationSlug}:${criterionSlug}`}
      organizationSlug={organizationSlug}
      criterionSlug={criterionSlug}
      fromCase={fromCase}
      sectionKey={sectionKey}
    />
  );
}

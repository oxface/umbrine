import { createFileRoute } from '@tanstack/react-router';
import { InterviewContentItemView } from '@/features/interview-content/editor/InterviewContentItemView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interview-content/$itemSlug/',
)({
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug, itemSlug } = Route.useParams();
  const { fromCriterion } = Route.useSearch();
  return (
    <InterviewContentItemView
      key={[organizationSlug, itemSlug].join(':')}
      organizationSlug={organizationSlug}
      itemSlug={itemSlug}
      fromCriterion={fromCriterion}
    />
  );
}

import { createFileRoute } from '@tanstack/react-router';
import { HandbookDraftView } from '@/features/handbook/HandbookDraftView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/handbook/pages/$pageSlug',
)({
  component: HandbookDraft,
});

function HandbookDraft() {
  const { organizationSlug, pageSlug } = Route.useParams();
  return (
    <HandbookDraftView
      key={`${organizationSlug}:${pageSlug}`}
      organizationSlug={organizationSlug}
      pageSlug={pageSlug}
    />
  );
}

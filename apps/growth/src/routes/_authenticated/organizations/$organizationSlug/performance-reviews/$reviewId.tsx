import { createFileRoute } from '@tanstack/react-router';
import { PerformanceReviewView } from '@/features/performance-reviews/PerformanceReviewView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/performance-reviews/$reviewId',
)({
  validateSearch: (
    search: Record<string, unknown>,
  ): { participantId?: string; section?: 'result' } => ({
    section: search.section === 'result' ? 'result' : undefined,
    participantId:
      typeof search.participantId === 'string' &&
      /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(search.participantId)
        ? search.participantId.toLowerCase()
        : undefined,
  }),
  component: Page,
});

function Page() {
  const { organizationSlug, reviewId } = Route.useParams();
  const { participantId, section } = Route.useSearch();
  return (
    <PerformanceReviewView
      organizationSlug={organizationSlug}
      reviewId={reviewId}
      participantId={participantId}
      resultRequested={section === 'result'}
    />
  );
}

import type { ReactNode } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useTranslation } from '@umbrine/i18n';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { accessApi } from '@/shared/access/api';
import { AssignedReviewRequests } from './AssignedReviewRequests';
import { PerformanceReviewList } from './PerformanceReviewList';
import { ReviewScheduleView } from './schedule/ReviewScheduleView';

export type ReviewSection = 'reviews' | 'requests' | 'schedule';

export function PerformanceReviewsWorkspace({
  organizationSlug,
  section,
  personSlug,
  onSection,
  onPerson,
}: {
  organizationSlug: string;
  section: ReviewSection;
  personSlug?: string;
  onSection: (value: ReviewSection) => void;
  onPerson: (personSlug?: string) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const { user } = useAccount();
  const permissions = useQuery({
    queryKey: ['permissions', user.id, organizationSlug],
    queryFn: () => accessApi.permissions(organizationSlug),
  });
  const canPrepare = permissions.data?.includes('growth.review.prepare') ?? false;
  const canConfigure = permissions.data?.includes('growth.review.recurrence.configure') ?? false;
  const reviews = (
    <PerformanceReviewList organizationSlug={organizationSlug} canPrepare={canPrepare} />
  );
  const items: { value: ReviewSection; label: string; content: ReactNode }[] = [
    { value: 'reviews', label: t(($) => $.reviewsTab), content: reviews },
  ];
  if (canPrepare) {
    items.push({
      value: 'requests',
      label: t(($) => $.requestsTab),
      content: <AssignedReviewRequests organizationSlug={organizationSlug} />,
    });
  }

  if (canPrepare || canConfigure) {
    items.push({
      value: 'schedule',
      label: t(($) => $.scheduleTab),
      content: (
        <ReviewScheduleView
          organizationSlug={organizationSlug}
          canPrepare={canPrepare}
          canConfigure={canConfigure}
          personSlug={personSlug}
          onPerson={onPerson}
        />
      ),
    });
  }

  return (
    <PageLayout>
      <div className="grid gap-2">
        <div className="flex items-center gap-2">
          <h1 className="m-0">{t(($) => $.title)}</h1>
          <ContextHelp article="growth/performance-reviews" label={t(($) => $.title)} />
        </div>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.description)}</p>
      </div>
      {items.length > 1 ? (
        <RecordTabs
          label={t(($) => $.reviewSections)}
          value={section}
          onValueChange={(value) => {
            if (value === 'reviews' || value === 'requests' || value === 'schedule')
              onSection(value);
          }}
          items={items}
        />
      ) : (
        reviews
      )}
    </PageLayout>
  );
}

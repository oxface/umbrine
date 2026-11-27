import type { Ref } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import type { InboxItem } from './inbox-item';
import { growthObjectiveLink } from '@/app/growth-links';
import { useInboxTaskLabels } from './inbox-presentation';
import { InboxAssessmentTask } from './InboxAssessmentTask';
import { InboxChecklistTask } from './InboxChecklistTask';
import { InboxExpertTask } from './InboxExpertTask';
import { InboxLeaveTask } from './InboxLeaveTask';
import { InboxReviewPreparationTask } from './InboxReviewPreparationTask';
import { InboxObjectiveTask } from './InboxObjectiveTask';
import { UnavailableTask } from './UnavailableTask';
import type { InboxOutcome } from './useInbox';

type TaskProps = {
  organizationSlug: string;
  item?: InboxItem;
  refreshInbox: () => Promise<unknown>;
  onResolved: (item: InboxItem, result: InboxOutcome) => Promise<void>;
};

export function InboxTaskWorkspace({
  headingRef,
  onBack,
  ...task
}: TaskProps & {
  headingRef: Ref<HTMLHeadingElement>;
  onBack?: () => Promise<void>;
}) {
  const { t } = useTranslation('employee');
  const taskLabels = useInboxTaskLabels();
  const { item, organizationSlug } = task;
  const labels = item && taskLabels(item);

  return (
    <section
      aria-label={t(($) => $.workspace)}
      className="min-w-0 space-y-5 rounded-xl border border-border bg-card p-4 sm:p-5"
    >
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 space-y-2">
          {onBack && (
            <Button variant="ghost" className="lg:hidden" onClick={() => void onBack()}>
              {t(($) => $.backToInbox)}
            </Button>
          )}
          <div>
            {labels && <p className="text-sm font-medium text-primary">{labels.action}</p>}
            <h2 ref={headingRef} tabIndex={-1} className="wrap-break-word">
              {labels?.title ?? t(($) => $.workspace)}
            </h2>
            {labels?.person && <p className="text-sm text-muted-foreground">{labels.person}</p>}
          </div>
        </div>
        {item?.kind === 'objective' && (
          <a
            className="text-sm font-medium text-primary hover:underline"
            href={growthObjectiveLink(
              organizationSlug,
              item.objectiveSlug,
              item.action === 'ReviseClaim',
            )}
            target="_blank"
            rel="noopener"
          >
            {t(($) => $.openGrowth)}
            <span className="sr-only"> {t(($) => $.opensInNewTab)}</span>
          </a>
        )}
      </div>
      <InboxTaskContent {...task} />
    </section>
  );
}

function InboxTaskContent({ organizationSlug, item, refreshInbox, onResolved }: TaskProps) {
  switch (item?.kind) {
    case 'expert':
      return (
        <InboxExpertTask
          organizationSlug={organizationSlug}
          id={item.id}
          refreshInbox={refreshInbox}
          onResolved={(status) => onResolved(item, { kind: 'expert', status })}
        />
      );
    case 'leave':
      return (
        <InboxLeaveTask
          organizationSlug={organizationSlug}
          item={item}
          refreshInbox={refreshInbox}
          onResolved={() => onResolved(item, { kind: 'leave' })}
        />
      );
    case 'objective':
      return (
        <InboxObjectiveTask
          organizationSlug={organizationSlug}
          item={item}
          refreshInbox={refreshInbox}
          onResolved={(review) => onResolved(item, { kind: 'growth', status: review.status })}
        />
      );
    case 'review-preparation':
      return <InboxReviewPreparationTask organizationSlug={organizationSlug} item={item} />;
    case 'assessment':
      return <InboxAssessmentTask organizationSlug={organizationSlug} item={item} />;
    case 'checklist':
      return (
        <InboxChecklistTask
          organizationSlug={organizationSlug}
          item={item.checklist}
          process={item.process}
          refreshInbox={refreshInbox}
          onResolved={() => onResolved(item, { kind: item.process })}
        />
      );
    default:
      return <UnavailableTask />;
  }
}

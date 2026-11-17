import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { WorkflowNotice } from '@umbrine/ui/components/workflow-notice';
import { Button } from '@umbrine/ui/components/button';
import { ArrowRightIcon } from 'lucide-react';
import type { Review } from './api';

export function ReviewFeedback({
  review,
  userId,
  onOpen,
}: {
  review: Review;
  userId: string;
  onOpen: (section: string) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const participants = review.participants.filter(
    (person) => person.isActive && person.person.userId === userId && person.needsRevision,
  );
  const returned = review.history
    .filter(
      (event) =>
        event.action === 'review.work-returned' &&
        event.participantIds?.some((id) => participants.some((person) => person.id === id)),
    )
    .at(-1);
  const resultReturn = review.canConsolidate
    ? review.history.filter((event) => event.action === 'review.consolidation-returned').at(-1)
    : undefined;
  const notice = returned ?? resultReturn;
  if (notice?.reason)
    return (
      <WorkflowNotice
        destructive
        title={t(($) => $.revisionRequested)}
        attribution={`${notice.actor.name} · ${formatDateTime(notice.occurredAt)}`}
        action={
          <Button variant="outline" onClick={() => onOpen(returned ? 'assessments' : 'result')}>
            <ArrowRightIcon aria-hidden="true" />
            {t(($) => $.reviseAssessment)}
          </Button>
        }
      >
        {notice.reason}
        {!!notice.skillSlugs?.length && (
          <p className="mt-2 text-sm">
            {notice.skillSlugs
              .map((slug) => review.skills.find((skill) => skill.skillSlug === slug)?.name ?? slug)
              .join(', ')}
          </p>
        )}
      </WorkflowNotice>
    );
  if (review.state === 'Closed')
    return (
      <WorkflowNotice
        title={t(($) => $.approvedResult)}
        action={
          <Button variant="outline" onClick={() => onOpen('result')}>
            <ArrowRightIcon aria-hidden="true" />
            {t(($) => $.viewResult)}
          </Button>
        }
      >
        {t(($) => $.closedHelp)}
      </WorkflowNotice>
    );
  return null;
}

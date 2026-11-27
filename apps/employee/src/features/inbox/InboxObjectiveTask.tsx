import { useAccount } from '@umbrine/auth';
import {
  ObjectiveCancellation,
  ObjectiveReturnNotice,
  OwnAssessment,
  ReviewDecision,
  type Review,
} from '@umbrine/growth-objective-work';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import type { ObjectiveInboxItem } from './inbox-item';
import { UnavailableTask } from './UnavailableTask';
import { useObjectiveReviewTask, useObjectiveRevisionTask } from './useObjectiveInboxTask';

type Props = {
  organizationSlug: string;
  item: ObjectiveInboxItem;
  onResolved: (review: Review) => Promise<void>;
  refreshInbox: () => Promise<unknown>;
};

export function InboxObjectiveTask(props: Props) {
  return props.item.action === 'ReviseClaim' ? (
    <RevisionTask {...props} />
  ) : (
    <ReviewTask {...props} />
  );
}

function ReviewTask({ organizationSlug, item, onResolved, refreshInbox }: Props) {
  const { t } = useTranslation('employee');
  const { user } = useAccount();
  const { unavailable, workspaceQuery, reload } = useObjectiveReviewTask(
    organizationSlug,
    user.id,
    item,
    refreshInbox,
  );
  if (unavailable) return <UnavailableTask />;

  return (
    <QueryContent state={workspaceQuery} loading={t(($) => $.loadingTask)}>
      {({ objective, review }) =>
        item.action === 'ReviewObjectiveCancellation' ? (
          <ObjectiveCancellation
            organizationSlug={organizationSlug}
            objective={objective}
            review={review}
            scope="reviewer"
            onSaved={onResolved}
          />
        ) : (
          <ReviewDecision
            focused
            organizationSlug={organizationSlug}
            userId={user.id}
            objectiveSlug={item.objectiveSlug}
            objective={objective}
            review={review}
            onDecided={onResolved}
            reload={reload}
          />
        )
      }
    </QueryContent>
  );
}

function RevisionTask({ organizationSlug, item, onResolved, refreshInbox }: Props) {
  const { t } = useTranslation('employee');
  const { t: growthText } = useTranslation('objectiveReviews');
  const { user } = useAccount();
  const { unavailable, workspaceQuery, fetching, refreshAfterRefusal } = useObjectiveRevisionTask(
    organizationSlug,
    user.id,
    item.objectiveSlug,
    refreshInbox,
  );
  if (unavailable) return <UnavailableTask />;

  return (
    <QueryContent state={workspaceQuery} loading={t(($) => $.loadingTask)}>
      {({ objective, review }) => (
        <>
          <ObjectiveReturnNotice review={review} />
          {!review.assessors.some((assessor) => assessor.isReady) && (
            <p className="text-sm text-destructive">{growthText(($) => $.notReady)}</p>
          )}
          <OwnAssessment
            organizationSlug={organizationSlug}
            userId={user.id}
            objective={objective}
            review={review}
            fetching={fetching}
            disabled={false}
            onSaved={onResolved}
            onRefused={() => void refreshAfterRefusal()}
          />
        </>
      )}
    </QueryContent>
  );
}

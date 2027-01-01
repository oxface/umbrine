import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { CheckCheckIcon, RotateCcwIcon, XIcon, UsersIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { ActionsMenu } from '@umbrine/ui/components/actions-menu';
import { DropdownMenuItem } from '@umbrine/ui/components/dropdown-menu';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { performanceApi, type Review } from './api';
import { ReviewCoordination } from './ReviewCoordination';
import { useReviewMutation } from './useReviewMutation';

type Action = 'returnWork' | 'returnResult' | 'cancel';
export function ReviewActions({
  organizationSlug,
  userId,
  review,
}: {
  organizationSlug: string;
  userId: string;
  review: Review;
}) {
  const { t } = useTranslation('performanceReviews');
  const [managing, setManaging] = useState(false);
  const [action, setAction] = useState<Action | null>(null);
  const approve = useReviewMutation(organizationSlug, userId, review.id, () => {
    const consolidation = review.consolidation;
    if (!consolidation) throw new Error('No consolidated result is available for approval.');

    return performanceApi.decide(organizationSlug, review.id, {
      expectedVersion: review.version,
      consolidationVersion: consolidation.version,
      approve: true,
      reason: '',
    });
  });
  return (
    <div className="space-y-4">
      <div className="flex items-center gap-2">
        {review.canApprove && (
          <Button disabled={approve.isPending} onClick={() => approve.mutate()}>
            <CheckCheckIcon aria-hidden="true" />
            {t(($) => $.approve)}
          </Button>
        )}
        {(review.canApprove || review.canReturn || review.canCancel || review.canCoordinate) && (
          <ActionsMenu label={t(($) => $.controls)} disabled={approve.isPending}>
            {review.canCoordinate && (
              <DropdownMenuItem onClick={() => setManaging(true)}>
                <UsersIcon aria-hidden="true" />
                {t(($) => $.manage)}
              </DropdownMenuItem>
            )}
            {review.canApprove && (
              <DropdownMenuItem onClick={() => setAction('returnResult')}>
                <RotateCcwIcon aria-hidden="true" />
                {t(($) => $.returnResult)}
              </DropdownMenuItem>
            )}
            {review.canReturn && (
              <DropdownMenuItem onClick={() => setAction('returnWork')}>
                <RotateCcwIcon aria-hidden="true" />
                {t(($) => $.returnWork)}
              </DropdownMenuItem>
            )}
            {review.canCancel && (
              <DropdownMenuItem onClick={() => setAction('cancel')}>
                <XIcon aria-hidden="true" />
                {t(($) => $.cancel)}
              </DropdownMenuItem>
            )}
          </ActionsMenu>
        )}
      </div>
      <ErrorMessage error={approve.error} />
      {managing && (
        <ReviewCoordination
          organizationSlug={organizationSlug}
          userId={userId}
          review={review}
          onClose={() => setManaging(false)}
        />
      )}
      {action && (
        <ActionPanel
          action={action}
          organizationSlug={organizationSlug}
          userId={userId}
          review={review}
          onClose={() => setAction(null)}
        />
      )}
    </div>
  );
}
function ActionPanel({
  action,
  organizationSlug,
  userId,
  review,
  onClose,
}: {
  action: Action;
  organizationSlug: string;
  userId: string;
  review: Review;
  onClose: () => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const form = useForm({
    defaultValues: { reason: '', participantId: '', skills: [] as string[] },
  });
  const value = useSelector(form.store, (state) => state.values);
  const mutation = useReviewMutation(organizationSlug, userId, review.id, async () => {
    const expectedVersion = review.version;
    const consolidation = review.consolidation;
    if (action === 'returnResult' && !consolidation)
      throw new Error('No consolidated result is available to return.');

    const result =
      action === 'cancel'
        ? await performanceApi.cancel(organizationSlug, review.id, {
            expectedVersion,
            reason: value.reason,
          })
        : action === 'returnResult'
          ? await performanceApi.decide(organizationSlug, review.id, {
              expectedVersion,
              consolidationVersion: consolidation!.version,
              approve: false,
              reason: value.reason,
            })
          : await performanceApi.returnWork(organizationSlug, review.id, {
              expectedVersion,
              reason: value.reason,
              participantIds: [value.participantId],
              skillSlugs: value.skills,
            });
    onClose();
    return result;
  });
  useUnsavedChanges(!!value.reason || mutation.isPending);
  return (
    <RecordPanel title={t(($) => $[action])} onClose={onClose} busy={mutation.isPending}>
      <div className="space-y-5">
        {action === 'returnWork' && (
          <>
            <p className="text-sm">{t(($) => $.returnHelp)}</p>
            <FieldSelect
              label={t(($) => $.participants)}
              value={value.participantId}
              disabled={mutation.isPending}
              options={[
                { value: '', label: t(($) => $.choose) },
                ...review.participants
                  .filter((p) => p.isActive)
                  .map((p) => ({
                    value: p.id,
                    label: `${p.person.name} · ${review.stages.find((s) => s.key === p.stageKey)?.name}`,
                  })),
              ]}
              onChange={(id) => form.setFieldValue('participantId', id)}
            />
            {review.skills.map((skill) => (
              <label className="flex items-center gap-2 text-sm" key={skill.skillSlug}>
                <Checkbox
                  checked={value.skills.includes(skill.skillSlug)}
                  disabled={mutation.isPending}
                  onCheckedChange={(checked) =>
                    form.setFieldValue(
                      'skills',
                      checked
                        ? [...value.skills, skill.skillSlug]
                        : value.skills.filter((slug) => slug !== skill.skillSlug),
                    )
                  }
                />
                {skill.name}
              </label>
            ))}
          </>
        )}
        <TextField
          label={t(($) => $.returnReason)}
          value={value.reason}
          disabled={mutation.isPending}
          onChange={(reason) => form.setFieldValue('reason', reason)}
          rows={4}
        />
        <ErrorMessage error={mutation.error} />
        <Button
          variant={action === 'cancel' ? 'destructive' : 'default'}
          disabled={
            !value.reason.trim() ||
            mutation.isPending ||
            (action === 'returnWork' && (!value.participantId || !value.skills.length))
          }
          onClick={() => mutation.mutate()}
        >
          {action === 'cancel' ? (
            <XIcon aria-hidden="true" />
          ) : (
            <RotateCcwIcon aria-hidden="true" />
          )}
          {t(($) => $[action])}
        </Button>
      </div>
    </RecordPanel>
  );
}

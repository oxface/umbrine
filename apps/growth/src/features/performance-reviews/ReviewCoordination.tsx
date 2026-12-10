import { useLayoutEffect, useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useForm, useSelector } from '@tanstack/react-form';
import { CheckIcon, PlusIcon, RefreshCwIcon, Trash2Icon, UserRoundPenIcon } from 'lucide-react';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { WorkflowNotice } from '@umbrine/ui/components/workflow-notice';
import { performanceApi, type Review } from './api';
import { reviewKey } from './query-keys';
import { coordinationChanged, coordinationForm, reviewAdvanced } from './review-coordination';
import { ReviewScopePicker } from './ReviewScopePicker';
import { useReviewMutation } from './useReviewMutation';

export function ReviewCoordination({
  organizationSlug,
  userId,
  review,
  onClose,
}: {
  organizationSlug: string;
  userId: string;
  review: Review;
  onClose: () => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const cache = useQueryClient();
  const [picking, setPicking] = useState(false);
  // Every action is bound to the review snapshot whose values the panel shows.
  const [base, setBase] = useState(review);
  const [replacement, setReplacement] = useState(() => coordinationForm(review));
  const form = useForm({ defaultValues: replacement });
  const value = useSelector(form.store, (state) => state.values);
  const set = form.setFieldValue;
  useLayoutEffect(() => {
    form.reset(replacement);
  }, [form, replacement]);
  const candidates = useQuery({
    queryKey: ['growth-performance-candidates', userId, organizationSlug],
    queryFn: () => performanceApi.candidates(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const mutation = useReviewMutation(
    organizationSlug,
    userId,
    review.id,
    async (action: 'responsibilities' | 'add' | 'replace' | 'remove' | 'scope') => {
      const expectedVersion = base.version;
      const reason = value.reason;
      const result =
        action === 'responsibilities'
          ? await performanceApi.responsibilities(organizationSlug, review.id, {
              expectedVersion,
              reason,
              consolidatorUserId: value.consolidatorUserId,
              approverUserId: value.approverUserId,
              coordinatorUserIds: value.coordinatorUserIds,
            })
          : action === 'add'
            ? await performanceApi.addAssessor(organizationSlug, review.id, {
                expectedVersion,
                reason,
                stageKey: value.stageKey,
                userId: value.userId,
                required: value.required,
              })
            : action === 'replace'
              ? await performanceApi.replaceParticipant(organizationSlug, review.id, {
                  expectedVersion,
                  reason,
                  participantId: value.participantId,
                  userId: value.userId,
                })
              : action === 'remove'
                ? await performanceApi.removeParticipant(organizationSlug, review.id, {
                    expectedVersion,
                    reason,
                    participantId: value.participantId,
                  })
                : await performanceApi.changeScope(organizationSlug, review.id, {
                    expectedVersion,
                    reason,
                    skills: value.skills,
                  });
      onClose();
      return result;
    },
  );
  const run = (action: Parameters<typeof mutation.mutate>[0]) =>
    mutation.mutate(action, {
      onError: (error) => {
        // A refused stale save loads the newer review; the reconciliation below keeps the edits.
        if (error instanceof ApiError && error.status === 409)
          void cache.invalidateQueries({
            queryKey: reviewKey(userId, organizationSlug, review.id),
          });
      },
    });
  const stale = reviewAdvanced(review, base);
  const loadLatest = () => {
    setBase(review);
    setReplacement(coordinationForm(review, value));
  };
  // Untouched assignments follow a newer review; edited ones wait for an explicit reload.
  if (stale && !mutation.isPending && !coordinationChanged(value, base)) loadLatest();
  useUnsavedChanges(!!value.reason || mutation.isPending);
  const busy = mutation.isPending || !value.reason.trim() || stale;
  const options = [
    { value: '', label: t(($) => $.choose) },
    ...(candidates.data ?? []).map((p) => ({ value: p.userId, label: p.name })),
  ];
  return (
    <RecordPanel title={t(($) => $.manage)} onClose={onClose} busy={mutation.isPending}>
      <div className="space-y-5">
        <TextField
          label={t(($) => $.returnReason)}
          value={value.reason}
          onChange={(reason) => set('reason', reason)}
          rows={3}
        />
        <ErrorMessage error={mutation.error} />
        {stale && (
          <WorkflowNotice
            title={t(($) => $.coordinationChanged)}
            action={
              <Button
                variant="outline"
                onClick={() => {
                  mutation.reset();
                  loadLatest();
                }}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $.loadLatest)}
              </Button>
            }
          >
            {t(($) => $.coordinationChangedHelp)}
          </WorkflowNotice>
        )}
        <QueryContent state={candidates} loading={t(($) => $.loading)}>
          {() => (
            <RecordTabs
              label={t(($) => $.manage)}
              keepMounted
              items={[
                {
                  value: 'people',
                  label: t(($) => $.participants),
                  content: (
                    <div className="space-y-5">
                      <FieldSelect
                        label={t(($) => $.stage)}
                        value={value.stageKey}
                        onChange={(key) => set('stageKey', key)}
                        options={[
                          { value: '', label: t(($) => $.stage) },
                          ...review.stages.map((stage) => ({
                            value: stage.key,
                            label: stage.name,
                          })),
                        ]}
                      />
                      <FieldSelect
                        label={t(($) => $.actor)}
                        value={value.userId}
                        onChange={(id) => set('userId', id)}
                        options={options}
                      />
                      <label className="flex items-center gap-2 text-sm">
                        <Checkbox
                          checked={value.required}
                          onCheckedChange={(required) => set('required', required === true)}
                        />
                        {t(($) => $.required)}
                      </label>
                      <Button
                        disabled={busy || !value.userId || !value.stageKey}
                        onClick={() => run('add')}
                      >
                        <PlusIcon aria-hidden="true" />
                        {t(($) => $.addPerson)}
                      </Button>
                      <FieldSelect
                        label={t(($) => $.participants)}
                        value={value.participantId}
                        onChange={(id) => set('participantId', id)}
                        options={[
                          { value: '', label: t(($) => $.choose) },
                          ...review.participants
                            .filter((p) => p.isActive)
                            .map((p) => ({
                              value: p.id,
                              label: `${p.person.name} · ${review.stages.find((s) => s.key === p.stageKey)?.name}`,
                            })),
                        ]}
                      />
                      <div className="flex flex-wrap gap-2">
                        <Button
                          variant="outline"
                          disabled={busy || !value.userId || !value.participantId}
                          onClick={() => run('replace')}
                        >
                          <UserRoundPenIcon aria-hidden="true" />
                          {t(($) => $.replace)}
                        </Button>
                        <Button
                          variant="destructive"
                          disabled={busy || !value.participantId}
                          onClick={() => run('remove')}
                        >
                          <Trash2Icon aria-hidden="true" />
                          {t(($) => $.remove)}
                        </Button>
                      </div>
                    </div>
                  ),
                },
                {
                  value: 'responsibilities',
                  label: t(($) => $.responsibilities),
                  content: (
                    <div className="space-y-5">
                      <FieldSelect
                        label={t(($) => $.consolidator)}
                        value={value.consolidatorUserId}
                        onChange={(id) => set('consolidatorUserId', id)}
                        options={options}
                      />
                      <FieldSelect
                        label={t(($) => $.approver)}
                        value={value.approverUserId}
                        onChange={(id) => set('approverUserId', id)}
                        options={options}
                      />
                      <h3>{t(($) => $.coordinators)}</h3>
                      {(candidates.data ?? []).map((person) => (
                        <label key={person.userId} className="flex items-center gap-2 text-sm">
                          <Checkbox
                            checked={value.coordinatorUserIds.includes(person.userId)}
                            onCheckedChange={(checked) =>
                              set(
                                'coordinatorUserIds',
                                checked
                                  ? [...value.coordinatorUserIds, person.userId]
                                  : value.coordinatorUserIds.filter((id) => id !== person.userId),
                              )
                            }
                          />
                          {person.name}
                        </label>
                      ))}
                      <Button
                        disabled={busy || !value.consolidatorUserId || !value.approverUserId}
                        onClick={() => run('responsibilities')}
                      >
                        <CheckIcon aria-hidden="true" />
                        {t(($) => $.save)}
                      </Button>
                    </div>
                  ),
                },
                {
                  value: 'scope',
                  label: t(($) => $.scope),
                  content: (
                    <div className="space-y-5">
                      <p className="text-sm">{t(($) => $.scopeHelp)}</p>
                      <Button variant="outline" onClick={() => setPicking(true)}>
                        <PlusIcon aria-hidden="true" />
                        {t(($) => $.addSkill)}
                      </Button>
                      {value.skills.map((skill) => (
                        <div
                          className="flex items-center justify-between gap-2"
                          key={skill.skillSlug}
                        >
                          <span>
                            {review.skills.find((s) => s.skillSlug === skill.skillSlug)?.name ??
                              t(($) => $.skill)}{' '}
                            · {skill.targetLevelKey}
                          </span>
                          <Button
                            size="icon"
                            variant="ghost"
                            aria-label={t(($) => $.remove)}
                            onClick={() =>
                              set(
                                'skills',
                                value.skills.filter((s) => s.skillSlug !== skill.skillSlug),
                              )
                            }
                          >
                            <Trash2Icon aria-hidden="true" />
                          </Button>
                        </div>
                      ))}
                      <Button disabled={busy || !value.skills.length} onClick={() => run('scope')}>
                        <CheckIcon aria-hidden="true" />
                        {t(($) => $.save)}
                      </Button>
                    </div>
                  ),
                },
              ]}
            />
          )}
        </QueryContent>
        {picking && (
          <ReviewScopePicker
            organizationSlug={organizationSlug}
            userId={userId}
            existing={value.skills.map((s) => s.skillSlug)}
            onClose={() => setPicking(false)}
            onAdd={(skill) => {
              set('skills', [...value.skills, skill]);
              setPicking(false);
            }}
          />
        )}
      </div>
    </RecordPanel>
  );
}

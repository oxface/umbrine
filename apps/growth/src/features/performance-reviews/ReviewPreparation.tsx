import { useState } from 'react';
import { keepPreviousData, useIsMutating, useQuery, useQueryClient } from '@tanstack/react-query';
import { PlayIcon, PlusIcon, Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { EditorStatus } from '@umbrine/growth-objective-work';
import { performanceApi, type Review } from './api';
import { reviewKey, reviewMutationKey, reviewRefused } from './query-keys';
import { ReviewAssistant } from './ReviewAssistant';
import { ReviewProfiles } from './ReviewProfiles';
import { ReviewAssessorCoverage } from './ReviewAssessorCoverage';
import { ReviewPeople } from './ReviewPeople';
import { ReviewScopePicker } from './ReviewScopePicker';
import { useReviewMutation } from './useReviewMutation';

export function ReviewPreparation({
  organizationSlug,
  review,
  userId,
}: {
  organizationSlug: string;
  review: Review;
  userId: string;
}) {
  const { t } = useTranslation('performanceReviews');
  const queryClient = useQueryClient();
  const [scopeOpen, setScopeOpen] = useState(false);
  const [assistanceApplying, setAssistanceApplying] = useState(false);
  const transitioning =
    useIsMutating({
      mutationKey: reviewMutationKey(userId, organizationSlug, review.id),
    }) > 0;
  useUnsavedChanges(transitioning);
  const editor = useRecordEditor({
    initial: review,
    editable: review.canPrepare && !assistanceApplying && !transitioning,
    queryKey: reviewKey(userId, organizationSlug, review.id),
    historyKey: ['growth-performance-reviews', userId, organizationSlug],
    valuesOf: (value: Review) => value.preparation,
    saveRecord: (content, record) =>
      performanceApi
        .savePreparation(organizationSlug, record.id, {
          content,
          expectedVersion: record.version,
        })
        .catch(async (error) => {
          await reviewRefused(queryClient, userId, organizationSlug, review.id, error);
          throw error;
        }),
    loadRecord: () =>
      performanceApi.get(organizationSlug, review.id).catch(async (error) => {
        await reviewRefused(queryClient, userId, organizationSlug, review.id, error);
        throw error;
      }),
  });
  const candidates = useQuery({
    queryKey: ['growth-performance-candidates', userId, organizationSlug],
    queryFn: () => performanceApi.candidates(organizationSlug),
    enabled: review.canCoordinate,
    meta: { errorDisplay: 'inline' },
  });
  const suggestions = useQuery({
    queryKey: ['growth-review-suggestions', userId, organizationSlug, review.id],
    queryFn: () => performanceApi.suggestions(organizationSlug, review.id),
    enabled: review.canPrepare,
    meta: { errorDisplay: 'inline' },
  });
  const coverage = useQuery({
    queryKey: [
      'growth-assessor-coverage',
      userId,
      organizationSlug,
      review.id,
      editor.record.version,
    ],
    queryFn: () => performanceApi.assessorCoverage(organizationSlug, review.id),
    enabled: review.canPrepare && editor.record.preparation.skills.length > 0,
    placeholderData: keepPreviousData,
    meta: { errorDisplay: 'inline' },
  });
  const initiate = useReviewMutation(organizationSlug, userId, review.id, () =>
    performanceApi.initiate(organizationSlug, review.id, editor.record.version),
  );
  const content = editor.values;
  const scopeSlugs = new Set(content.skills.map(({ skillSlug }) => skillSlug));
  const savedCoverage =
    review.canPrepare && !coverage.error && coverage.data
      ? {
          skills: coverage.data.skills.filter(({ skillSlug }) => scopeSlugs.has(skillSlug)),
          matches: coverage.data.matches
            .map((match) => ({
              ...match,
              skillSlugs: match.skillSlugs.filter((slug) => scopeSlugs.has(slug)),
              evidence: match.evidence.filter((item) => scopeSlugs.has(item.skillSlug)),
            }))
            .filter((match) => match.skillSlugs.length > 0),
        }
      : undefined;
  const options = [
    { value: '', label: t(($) => $.choose) },
    ...Array.from(
      new Map(
        [...(review.assignedPeople ?? []), ...(candidates.data ?? [])].map((person) => [
          person.userId,
          person,
        ]),
      ).values(),
    ).map((person) => ({ value: person.userId, label: person.name })),
  ];
  const set = editor.form.setFieldValue;
  return (
    <fieldset disabled={assistanceApplying || transitioning} className="space-y-5 min-w-0">
      {review.canPrepare && (
        <EditorStatus
          dirty={editor.dirty}
          pending={editor.pending}
          error={editor.save.error ?? editor.reload.error}
          saveError={editor.save.error}
          retry={editor.retry}
          reload={() => editor.reload.mutate()}
        />
      )}
      <fieldset
        disabled={!review.canPrepare || editor.reload.isPending}
        className="space-y-5 min-w-0"
      >
        <div className="grid gap-4 sm:grid-cols-2">
          <TextField
            label={t(($) => $.name)}
            value={content.title}
            onChange={(value) => set('title', value)}
            maxLength={300}
          />
          <TextField
            label={t(($) => $.dueOn)}
            type="date"
            value={content.dueOn ?? ''}
            onChange={(value) => set('dueOn', value || null)}
          />
        </div>
        <TextField
          label={t(($) => $.reason)}
          value={content.reason}
          onChange={(value) => set('reason', value)}
          rows={3}
        />
        <label className="flex items-center gap-2 text-sm">
          <Checkbox
            checked={content.isPartial}
            onCheckedChange={(value) => set('isPartial', value === true)}
          />
          {t(($) => $.partial)}
        </label>
        {review.canPrepare ? (
          <ReviewProfiles
            organizationSlug={organizationSlug}
            userId={userId}
            content={content}
            onChange={(value) => {
              for (const field of Object.keys(value) as (keyof typeof content)[])
                editor.form.setFieldValue(field, value[field]);
            }}
          />
        ) : (
          <div className="grid gap-4 sm:grid-cols-2">
            <TextField
              label={t(($) => $.currentProfile)}
              value={content.currentProfile?.name ?? ''}
              disabled
              onChange={() => {}}
            />
            <TextField
              label={t(($) => $.targetProfile)}
              value={content.targetProfile?.name ?? ''}
              disabled
              onChange={() => {}}
            />
          </div>
        )}
        <ReviewPeople
          currentUserId={userId}
          content={content}
          candidates={Array.from(
            new Map(
              [
                ...(review.assignedPeople ?? []),
                ...(candidates.data ?? []),
                ...review.participants.map((p) => p.person),
              ].map((person) => [person.userId, person]),
            ).values(),
          )}
          suggestions={suggestions.data?.people ?? []}
          coverage={savedCoverage}
          directManager={suggestions.data?.directManager}
          employeeUserId={review.participants.find((p) => p.isSelfAssessment)?.person.userId}
          onChange={(value) => {
            for (const field of Object.keys(value) as (keyof typeof content)[])
              editor.form.setFieldValue(field, value[field]);
          }}
        />
        {review.canPrepare && savedCoverage && savedCoverage.skills.length === scopeSlugs.size && (
          <ReviewAssessorCoverage coverage={savedCoverage} stages={content.stages} />
        )}
        <ErrorMessage error={coverage.error} />
        <ErrorMessage error={suggestions.error} />
        <ErrorMessage error={candidates.error} />
        <details className="rounded-lg border border-border p-4">
          <summary className="cursor-pointer font-medium">{t(($) => $.configureStages)}</summary>
          <div className="mt-4 space-y-4">
            <div className="flex items-center justify-between gap-3">
              <h2>{t(($) => $.stages)}</h2>
              <Button
                variant="outline"
                onClick={() =>
                  set('stages', [
                    ...content.stages,
                    { key: crypto.randomUUID(), name: '', participants: [] },
                  ])
                }
              >
                <PlusIcon aria-hidden="true" />
                {t(($) => $.addStage)}
              </Button>
            </div>
            {content.stages.map((stage, index) => (
              <section key={stage.key} className="space-y-4 rounded-lg border border-border p-4">
                <div className="flex items-end gap-3">
                  <TextField
                    className="flex-1"
                    label={t(($) => $.stageName)}
                    value={stage.name}
                    onChange={(name) =>
                      set(
                        'stages',
                        content.stages.map((s, i) => (i === index ? { ...s, name } : s)),
                      )
                    }
                  />
                  <Button
                    variant="outline"
                    size="icon"
                    aria-label={t(($) => $.remove)}
                    onClick={() =>
                      set(
                        'stages',
                        content.stages.filter((_, i) => i !== index),
                      )
                    }
                  >
                    <Trash2Icon aria-hidden="true" />
                  </Button>
                </div>
                {stage.participants.map((participant) => (
                  <div key={participant.userId} className="flex flex-wrap items-center gap-3">
                    <span className="flex-1 text-sm">
                      {candidates.data?.find((p) => p.userId === participant.userId)?.name ??
                        review.participants.find((p) => p.person.userId === participant.userId)
                          ?.person.name}
                    </span>
                    <label className="flex items-center gap-2 text-sm">
                      <Checkbox
                        checked={participant.required}
                        onCheckedChange={(required) =>
                          set(
                            'stages',
                            content.stages.map((s, i) =>
                              i === index
                                ? {
                                    ...s,
                                    participants: s.participants.map((p) =>
                                      p.userId === participant.userId
                                        ? { ...p, required: required === true }
                                        : p,
                                    ),
                                  }
                                : s,
                            ),
                          )
                        }
                      />
                      {t(($) => $.required)}
                    </label>
                    <Button
                      variant="ghost"
                      size="icon"
                      aria-label={t(($) => $.remove)}
                      onClick={() =>
                        set(
                          'stages',
                          content.stages.map((s, i) =>
                            i === index
                              ? {
                                  ...s,
                                  participants: s.participants.filter(
                                    (p) => p.userId !== participant.userId,
                                  ),
                                }
                              : s,
                          ),
                        )
                      }
                    >
                      <Trash2Icon aria-hidden="true" />
                    </Button>
                  </div>
                ))}
                <FieldSelect
                  label={t(($) => $.addPerson)}
                  value=""
                  options={[
                    options[0]!,
                    ...options
                      .slice(1)
                      .filter(
                        (p) => !stage.participants.some((existing) => existing.userId === p.value),
                      ),
                  ]}
                  onChange={(value) => {
                    if (value)
                      set(
                        'stages',
                        content.stages.map((s, i) =>
                          i === index
                            ? {
                                ...s,
                                participants: [
                                  ...s.participants,
                                  { userId: value, required: true },
                                ],
                              }
                            : s,
                        ),
                      );
                  }}
                />
              </section>
            ))}
          </div>
        </details>
        <div className="flex items-center justify-between gap-3">
          <h2>{t(($) => $.skills)}</h2>
          <Button variant="outline" onClick={() => setScopeOpen(true)}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $.addSkill)}
          </Button>
        </div>
        <ul className="space-y-2 pl-0">
          {content.skills.map((skill) => (
            <li
              key={skill.skillSlug}
              className="flex list-none items-center justify-between gap-3 rounded-lg border border-border p-3"
            >
              <span className="text-sm">
                {editor.record.skills.find((s) => s.skillSlug === skill.skillSlug)?.name ??
                  skill.skillSlug}{' '}
                · {skill.targetLevelKey} ·{' '}
                {t(($) => (skill.pointKeys.length ? $.selectedPoints : $.fullSkill))}
              </span>
              <Button
                variant="ghost"
                size="icon"
                aria-label={t(($) => $.remove)}
                onClick={() =>
                  set(
                    'skills',
                    content.skills.filter((s) => s.skillSlug !== skill.skillSlug),
                  )
                }
              >
                <Trash2Icon aria-hidden="true" />
              </Button>
            </li>
          ))}
        </ul>
      </fieldset>
      {review.canPrepare && (
        <ReviewAssistant
          organizationSlug={organizationSlug}
          userId={userId}
          review={editor.record}
          kind="Preparation"
          disabled={editor.dirty || editor.pending || !!editor.save.error || initiate.isPending}
          onApplied={editor.replaceFromSavedRecord}
          onApplying={setAssistanceApplying}
        />
      )}
      {review.canPrepare && (
        <>
          <p className="text-sm text-muted-foreground">{t(($) => $.setupHelp)}</p>
          <ErrorMessage error={initiate.error} />
          <Button
            disabled={editor.dirty || editor.pending || !!editor.save.error || initiate.isPending}
            onClick={() => initiate.mutate()}
          >
            <PlayIcon aria-hidden="true" />
            {t(($) => $.initiate)}
          </Button>
        </>
      )}
      {scopeOpen && (
        <ReviewScopePicker
          organizationSlug={organizationSlug}
          userId={userId}
          existing={content.skills.map((s) => s.skillSlug)}
          onClose={() => setScopeOpen(false)}
          onAdd={(selection) => {
            set('skills', [...content.skills, selection]);
            setScopeOpen(false);
          }}
        />
      )}
    </fieldset>
  );
}

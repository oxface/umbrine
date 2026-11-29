import { useEffect, useMemo, useState } from 'react';
import { useIsMutating, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { SendIcon, CheckIcon, CopyIcon, ArrowRightIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { TextField } from '@umbrine/ui/components/text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { PriorResult, priorResult, reusedFinding } from './ReviewReuse';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { EditorStatus } from '@umbrine/growth-objective-work';
import { performanceApi, type Review, type Content, type Scope, type Finding } from './api';
import { reviewKey, reviewMutationKey, reviewRefused } from './query-keys';
import { useReviewMutation } from './useReviewMutation';
import { ReviewAssistant } from './ReviewAssistant';
import { PrepareSelfAssessment } from './PrepareSelfAssessment';
import { ReviewFindingEditor } from './ReviewFindingEditor';
import { ReviewCoverageCheck } from './ReviewCoverageCheck';
import { ReviewRecordedWork } from './ReviewRecordedWork';
import { ReviewCoverageAttachments } from './ReviewCoverageAttachments';

export function ReviewAssessment({
  organizationSlug,
  userId,
  review,
  mode,
  participantId,
}: {
  organizationSlug: string;
  userId: string;
  review: Review;
  mode: 'participant' | 'consolidation';
  participantId?: string;
}) {
  const { t } = useTranslation('performanceReviews');
  const own = review.participants.filter(
    (p) => p.person.userId === userId && p.isActive && (!participantId || p.id === participantId),
  );
  const targeted = participantId ? own[0] : undefined;
  if (participantId && !targeted?.canEdit) {
    return (
      <p role="status">
        {t(($) =>
          targeted?.submitted && !targeted.needsRevision
            ? $.assessmentSubmitted
            : $.assessmentUnavailable,
        )}
      </p>
    );
  }
  return (
    <div className="space-y-6">
      {mode === 'participant' ? (
        <>
          {own.map((participant) => (
            <AssessmentEditor
              key={participant.id}
              organizationSlug={organizationSlug}
              userId={userId}
              review={review}
              participantId={participant.id}
            />
          ))}
          {!review.contributions.some((c) => c.submittedAt) && <p>{t(($) => $.noFeedback)}</p>}
          {review.contributions
            .filter((c) => c.submittedAt)
            .map((contribution) => (
              <section
                key={`${contribution.participantId}:${contribution.version}`}
                className="rounded-lg border border-border p-4"
              >
                <h3>
                  {
                    review.participants.find((p) => p.id === contribution.participantId)?.person
                      .name
                  }{' '}
                  · {t(($) => $.submitted)}
                </h3>
                {contribution.afterDisclosure && (
                  <Badge variant="outline">{t(($) => $.afterDisclosure)}</Badge>
                )}
                <ReadAssessment
                  content={contribution.content}
                  skills={contribution.scope}
                  sources={review.sources}
                />
              </section>
            ))}
        </>
      ) : (
        <AssessmentEditor organizationSlug={organizationSlug} userId={userId} review={review} />
      )}
    </div>
  );
}
type EditRecord = { version: Review['version']; content: Content; review: Review };
function AssessmentEditor({
  organizationSlug,
  userId,
  review,
  participantId,
}: {
  organizationSlug: string;
  userId: string;
  review: Review;
  participantId?: string;
}) {
  const { t } = useTranslation('performanceReviews');
  const queryClient = useQueryClient();
  const [selected, setSelected] = useState<string | null>(null);
  const [selectedSkills, setSelectedSkills] = useState<string[]>([]);
  const [assistanceApplying, setAssistanceApplying] = useState(false);
  const participant = review.participants.find((p) => p.id === participantId);
  const active = participantId ? (participant?.canEdit ?? false) : review.canConsolidate;
  const skills = participant?.requestedSkills.length
    ? review.skills.filter((scope) => participant.requestedSkills.includes(scope.skillSlug))
    : review.skills;
  const initial = useMemo(() => editRecord(review, participantId), [review, participantId]);
  const transitioning =
    useIsMutating({
      mutationKey: reviewMutationKey(userId, organizationSlug, review.id),
    }) > 0;
  useUnsavedChanges(transitioning);
  const editor = useRecordEditor({
    initial,
    editable: active && !assistanceApplying && !transitioning,
    queryKey: [
      'growth-performance-edit',
      userId,
      organizationSlug,
      review.id,
      participantId ?? 'result',
    ],
    historyKey: ['growth-performance-reviews', userId, organizationSlug],
    valuesOf: (record: EditRecord) => record.content,
    saveRecord: async (content, record) =>
      editRecord(
        participantId
          ? await performanceApi.saveContribution(organizationSlug, review.id, participantId, {
              expectedVersion: record.version,
              content,
            })
          : await performanceApi.saveConsolidation(organizationSlug, review.id, {
              expectedReviewVersion: record.review.version,
              expectedVersion: record.version,
              content,
            }),
        participantId,
      ),
    loadRecord: async () =>
      editRecord(await performanceApi.get(organizationSlug, review.id), participantId),
    onSaved: async (record) => {
      await queryClient.cancelQueries({ queryKey: reviewKey(userId, organizationSlug, review.id) });
      queryClient.setQueryData(reviewKey(userId, organizationSlug, review.id), record.review);
    },
  });
  useEffect(() => {
    if (editor.save.error)
      void reviewRefused(queryClient, userId, organizationSlug, review.id, editor.save.error);
    if (editor.reload.error)
      void reviewRefused(queryClient, userId, organizationSlug, review.id, editor.reload.error);
  }, [queryClient, userId, organizationSlug, review.id, editor.save.error, editor.reload.error]);
  const submit = useReviewMutation(organizationSlug, userId, review.id, (): Promise<Review> =>
    participantId
      ? performanceApi.submitContribution(organizationSlug, review.id, participantId, {
          expectedReviewVersion: editor.record.review.version,
          expectedVersion: editor.record.version,
        })
      : performanceApi.submitConsolidation(organizationSlug, review.id, {
          expectedReviewVersion: editor.record.review.version,
          expectedVersion: editor.record.version,
        }),
  );
  const prepareSelf = useReviewMutation(
    organizationSlug,
    userId,
    review.id,
    async (): Promise<Review> => {
      if (!participantId) throw new Error('A self-assessment participant is required.');
      const result = await performanceApi.prepareSelf(organizationSlug, review.id, participantId, {
        expectedReviewVersion: editor.record.review.version,
        expectedVersion: editor.record.version,
      });
      await editor.replaceFromSavedRecord(editRecord(result, participantId));
      return result;
    },
  );
  const reconsider = useReviewMutation(organizationSlug, userId, review.id, (): Promise<Review> =>
    performanceApi.saveConsolidation(organizationSlug, review.id, {
      expectedReviewVersion: editor.record.review.version,
      expectedVersion: editor.record.version,
      content: editor.values,
    }),
  );
  const setFinding = (finding: Finding) =>
    editor.form.setFieldValue(
      'skills',
      orderFindings([
        ...editor.values.skills.filter((f) => f.skillSlug !== finding.skillSlug),
        finding,
      ]),
    );
  const reusable = skills.filter(
    (scope) => selectedSkills.includes(scope.skillSlug) && priorResult(review, scope),
  );
  const selectedScope = skills.find((scope) => scope.skillSlug === selected);
  const selectedFinding = editor.values.skills.find((finding) => finding.skillSlug === selected);
  const recorded = new Set(
    editor.values.skills.filter(findingRecorded).map((finding) => finding.skillSlug),
  );
  const reviewable = participant?.needsRevision
    ? skills
    : skills.filter((scope) => !recorded.has(scope.skillSlug));
  const selectedIndex = skills.findIndex((scope) => scope.skillSlug === selected);
  const next = reviewable.find((scope) => skills.indexOf(scope) > selectedIndex) ?? reviewable[0];
  const nextToReview = (
    <Button
      variant="outline"
      disabled={!next || next.skillSlug === selected}
      onClick={() => setSelected(next?.skillSlug ?? null)}
    >
      {t(($) => $.nextToReview)}
      <ArrowRightIcon aria-hidden="true" />
    </Button>
  );
  return (
    <section
      aria-label={t(($) => (participantId ? $.ownAssessment : $.latestResult))}
      className="space-y-5"
    >
      <fieldset disabled={assistanceApplying || transitioning} className="contents">
        <h2>{t(($) => (participantId ? $.ownAssessment : $.latestResult))}</h2>
        {(active || editor.dirty || editor.pending || editor.save.error) && (
          <EditorStatus
            dirty={editor.dirty}
            pending={editor.pending}
            error={editor.save.error ?? editor.reload.error}
            saveError={editor.save.error}
            retry={editor.retry}
            reload={() => editor.reload.mutate()}
          />
        )}
        {participant?.afterDisclosure && (
          <Badge variant="outline">{t(($) => $.afterDisclosure)}</Badge>
        )}
        {!participantId && review.consolidation?.isStale && (
          <div className="space-y-3">
            <Badge variant="outline">{t(($) => $.staleResult)}</Badge>
            {active && (
              <Button
                variant="outline"
                disabled={editor.dirty || editor.pending || reconsider.isPending}
                onClick={() => reconsider.mutate()}
              >
                <CheckIcon aria-hidden="true" />
                {t(($) => $.reconsider)}
              </Button>
            )}
            <ErrorMessage error={reconsider.error} />
          </div>
        )}
        {active &&
          participantId &&
          participant?.person.userId === userId &&
          review.canIncludeSources &&
          participant.isSelfAssessment && (
            <PrepareSelfAssessment
              disabled={editor.dirty || editor.pending || !!editor.save.error}
              pending={prepareSelf.isPending}
              error={prepareSelf.error}
              onPrepare={() => prepareSelf.mutateAsync()}
            />
          )}
        {active && (
          <div className="flex flex-wrap gap-2">
            {([false, true] as const).map((reaffirmed) => (
              <Button
                key={String(reaffirmed)}
                variant="outline"
                disabled={!reusable.length}
                onClick={() => {
                  const replacements = reusable.map((scope) => {
                    const source = priorResult(review, scope)!;
                    return reusedFinding(
                      scope,
                      source,
                      reaffirmed,
                      t(($) => (reaffirmed ? $.reaffirmedNarrative : $.carriedNarrative), {
                        level:
                          scope.rubric.levels.find((level) => level.key === source.levelKey)
                            ?.label ?? t(($) => $.noLevel),
                        source: source.title,
                        date: source.assessedAt,
                      }),
                    );
                  });
                  editor.form.setFieldValue(
                    'skills',
                    orderFindings([
                      ...editor.values.skills.filter(
                        (finding) =>
                          !reusable.some((scope) => scope.skillSlug === finding.skillSlug),
                      ),
                      ...replacements,
                    ]),
                  );
                }}
              >
                {reaffirmed ? <CheckIcon aria-hidden="true" /> : <CopyIcon aria-hidden="true" />}
                {t(($) => (reaffirmed ? $.reaffirmSelected : $.carrySelected), {
                  count: reusable.length,
                })}
              </Button>
            ))}
          </div>
        )}
        {active && participantId && (
          <div className="flex flex-wrap items-center justify-between gap-2">
            <p className="text-sm text-muted-foreground">
              {participant?.needsRevision
                ? t(($) => $.skillsForRevision, { count: skills.length })
                : t(($) => $.assessmentProgress, {
                    recorded: skills.length - reviewable.length,
                    total: skills.length,
                  })}
            </p>
            {nextToReview}
          </div>
        )}
        <SkillFindings
          skills={skills}
          showReviewStatus={!!participantId && active && !participant?.needsRevision}
          content={editor.values}
          sources={review.sources}
          onSelect={setSelected}
          selection={active ? { selected: selectedSkills, onChange: setSelectedSkills } : undefined}
        />
        <TextField
          label={t(($) => $.overall)}
          value={editor.values.overallConclusion}
          onChange={(value) => editor.form.setFieldValue('overallConclusion', value)}
          rows={5}
          disabled={!active || assistanceApplying}
        />
        {active && (
          <ReviewAssistant
            organizationSlug={organizationSlug}
            userId={userId}
            review={editor.record.review}
            kind={participantId ? 'Contribution' : 'Consolidation'}
            participantId={participantId}
            disabled={
              editor.dirty ||
              editor.pending ||
              !!editor.save.error ||
              submit.isPending ||
              assistanceApplying
            }
            onApplied={async (result) =>
              editor.replaceFromSavedRecord(editRecord(result, participantId))
            }
            onApplying={setAssistanceApplying}
          />
        )}
        <ErrorMessage error={submit.error} />
        {(participant?.isSelfAssessment || (!participantId && active)) && (
          <ReviewCoverageCheck
            organizationSlug={organizationSlug}
            userId={userId}
            review={editor.record.review}
            kind={participantId ? 'SelfCoverage' : 'ConsolidationCoverage'}
            participantId={participantId}
            disabled={
              !active ||
              editor.dirty ||
              editor.pending ||
              !!editor.save.error ||
              submit.isPending ||
              assistanceApplying
            }
            onApplying={setAssistanceApplying}
            onApplied={async (result) =>
              editor.replaceFromSavedRecord(editRecord(result, participantId))
            }
          />
        )}
        {(participant?.isSelfAssessment || !participantId) && active && (
          <ReviewRecordedWork
            selfAssessment={!!participantId}
            organizationSlug={organizationSlug}
            userId={userId}
            review={editor.record.review}
            disabled={
              editor.dirty ||
              editor.pending ||
              !!editor.save.error ||
              submit.isPending ||
              assistanceApplying
            }
            onApplying={setAssistanceApplying}
            onApplied={async (result) =>
              editor.replaceFromSavedRecord(editRecord(result, participantId))
            }
          />
        )}
        <ReviewCoverageAttachments
          reports={(review.coverageReports ?? []).filter(
            (report) => report.participantId === (participantId ?? null),
          )}
        />
        {active && (
          <Button
            disabled={
              editor.dirty ||
              editor.pending ||
              !!editor.save.error ||
              submit.isPending ||
              assistanceApplying
            }
            onClick={() => submit.mutate()}
          >
            <SendIcon aria-hidden="true" />
            {t(($) => (participantId ? $.submit : $.submitResult))}
          </Button>
        )}
        {selectedScope && (
          <RecordPanel
            key={selectedScope.skillSlug}
            title={selectedScope.name}
            onClose={() => setSelected(null)}
            footer={
              active &&
              participantId && (
                <div className="flex flex-wrap justify-end gap-2">
                  {!selectedFinding && (
                    <Button
                      variant="outline"
                      disabled={assistanceApplying || transitioning}
                      onClick={() => setFinding(emptyFinding(selectedScope.skillSlug))}
                    >
                      {t(($) => $.markNotAssessed)}
                    </Button>
                  )}
                  {nextToReview}
                </div>
              )
            }
          >
            <PriorResult
              review={review}
              scope={selectedScope}
              finding={selectedFinding ?? emptyFinding(selectedScope.skillSlug)}
              disabled={!active || assistanceApplying || transitioning}
              onChange={setFinding}
            />
            <ReviewFindingEditor
              scope={selectedScope}
              finding={selectedFinding ?? emptyFinding(selectedScope.skillSlug)}
              onChange={setFinding}
              sources={review.sources}
              experiencePolicy={editor.record.review.experiencePolicy}
              experienceResult={editor.record.review.experienceResults?.find(
                (x) => x.skillSlug === selectedScope.skillSlug,
              )}
              consolidated={!participantId}
              disabled={!active || assistanceApplying || transitioning}
            />
          </RecordPanel>
        )}
      </fieldset>
    </section>
  );
}
function editRecord(review: Review, participantId?: string): EditRecord {
  const participant = review.participants.find((p) => p.id === participantId);
  const draft = review.contributions.find(
    (c) => c.participantId === participantId && !c.submittedAt,
  );
  const content = participantId
    ? (draft?.content ?? { skills: [], overallConclusion: '' })
    : (review.consolidation?.content ?? { skills: [], overallConclusion: '' });
  return {
    version: participantId ? (participant?.version ?? 0) : (review.consolidation?.version ?? 0),
    content: { ...content, skills: orderFindings(content.skills) },
    review,
  };
}

// Findings are keyed by skill; persistence collection order is not an editable assessment change.
function orderFindings(findings: Finding[]): Finding[] {
  return [...findings].sort((a, b) => a.skillSlug.localeCompare(b.skillSlug));
}

export function emptyFinding(skillSlug: string): Finding {
  return {
    skillSlug,
    outcome: 'NotAssessed',
    levelKey: null,
    narrative: '',
    assessedPointKeys: [],
    deferralReason: '',
    levelDecision: 'Retain',
    basis: 'NewAssessment',
    priorSourceId: null,
    experienceConfirmation: null,
  };
}
function findingRecorded(finding: Finding) {
  return (
    finding.outcome === 'NotAssessed' ||
    ((finding.outcome !== 'Demonstrated' || !!finding.levelKey) &&
      finding.narrative.trim().length > 0)
  );
}

export function SkillFindings({
  skills,
  content,
  onSelect,
  showReviewStatus = false,
  selection,
  sources = [],
}: {
  sources?: Review['sources'];
  showReviewStatus?: boolean;
  selection?: { selected: string[]; onChange: (value: string[]) => void };
  skills: Scope[];
  content: Content;
  onSelect: (slug: string) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const columns: ColumnDef<typeof collectionTableFeatures, Scope>[] = [
    ...(selection
      ? [
          {
            id: 'select',
            header: () => (
              <Checkbox
                aria-label={t(($) => $.selectAllSkills)}
                checked={
                  skills.length > 0 &&
                  skills.every((skill) => selection.selected.includes(skill.skillSlug))
                }
                onCheckedChange={(checked) =>
                  selection.onChange(checked ? skills.map((skill) => skill.skillSlug) : [])
                }
              />
            ),
            cell: ({ row }: { row: { original: Scope } }) => (
              <Checkbox
                aria-label={t(($) => $.selectSkill, { name: row.original.name })}
                checked={selection.selected.includes(row.original.skillSlug)}
                onCheckedChange={(checked) =>
                  selection.onChange(
                    checked
                      ? [...selection.selected, row.original.skillSlug]
                      : selection.selected.filter((slug) => slug !== row.original.skillSlug),
                  )
                }
              />
            ),
            enableSorting: false,
          },
        ]
      : []),
    { id: 'skill', header: t(($) => $.skill), accessorKey: 'name', enableSorting: false },
    {
      id: 'target',
      header: t(($) => $.target),
      accessorFn: (s) => s.rubric.levels.find((l) => l.key === s.targetLevelKey)?.label,
      enableSorting: false,
    },
    {
      id: 'finding',
      header: t(($) => $.outcome),
      enableSorting: false,
      cell: ({ row }) => {
        const finding = content.skills.find((f) => f.skillSlug === row.original.skillSlug);
        if (showReviewStatus && (!finding || !findingRecorded(finding)))
          return <Badge variant="outline">{t(($) => $.toReview)}</Badge>;
        if (finding?.basis === 'CarriedForward')
          return (
            <Badge variant="outline">
              {t(($) => $.CarriedForward)} ·{' '}
              {row.original.rubric.levels.find(
                (level) =>
                  level.key ===
                  sources.find((source) => source.id === finding.priorSourceId)?.levelKey,
              )?.label ?? t(($) => $.noLevel)}
            </Badge>
          );
        return (
          <Badge variant="secondary">
            {finding?.outcome === 'Demonstrated'
              ? (row.original.rubric.levels.find((l) => l.key === finding.levelKey)?.label ??
                t(($) => $.Demonstrated))
              : t(($) => $[finding?.outcome ?? 'NotAssessed'])}
          </Badge>
        );
      },
    },
    {
      id: 'comparison',
      header: t(($) => $.coverage),
      enableSorting: false,
      cell: ({ row }) => {
        const scope = row.original;
        const finding = content.skills.find((f) => f.skillSlug === scope.skillSlug);
        if (!finding || finding.outcome !== 'Demonstrated' || !finding.levelKey) return null;
        const actual = scope.rubric.levels.findIndex((l) => l.key === finding.levelKey);
        const target = scope.rubric.levels.findIndex((l) => l.key === scope.targetLevelKey);
        return (
          <span className="text-sm">
            {t(($) =>
              actual < target ? $.belowTarget : actual > target ? $.exceedsTarget : $.meetsTarget,
            )}
          </span>
        );
      },
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: skills,
    getRowId: (row) => row.skillSlug,
    manualPagination: true,
    manualSorting: true,
  });
  return (
    <div className="overflow-hidden rounded-lg border border-border">
      <CollectionResults
        table={table}
        label={t(($) => $.skills)}
        identityColumn="skill"
        recordLabel={(s) => s.name}
        onOpenRecord={(s) => onSelect(s.skillSlug)}
      />
    </div>
  );
}
function ReadAssessment({
  content,
  skills,
  sources,
}: {
  content: Content;
  skills: Scope[];
  sources: Review['sources'];
}) {
  const [selected, setSelected] = useState<string | null>(null);
  const scope = skills.find((s) => s.skillSlug === selected);
  return (
    <div className="space-y-4">
      <SkillFindings skills={skills} content={content} sources={sources} onSelect={setSelected} />
      <p className="whitespace-pre-wrap">{content.overallConclusion}</p>
      {scope && (
        <RecordPanel title={scope.name} onClose={() => setSelected(null)}>
          <ReviewFindingEditor
            scope={scope}
            finding={
              content.skills.find((f) => f.skillSlug === scope.skillSlug) ??
              emptyFinding(scope.skillSlug)
            }
            disabled
            onChange={() => {}}
            consolidated={false}
            sources={sources}
          />
        </RecordPanel>
      )}
    </div>
  );
}

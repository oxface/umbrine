import { useState, type ReactNode } from 'react';
import type { ReviewAssistant } from './ReviewAssistant';
import type { Objective } from './api';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQueries, useQueryClient } from '@tanstack/react-query';
import { CheckIcon, CornerDownLeftIcon, PlusIcon, RefreshCwIcon, Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { reviewApi, type Review, type FindingDraft, type Requirement } from './api';
import { RequirementFindings } from './RequirementFindings';
import { AgreementDetails, ClaimSnapshot } from './ReviewSnapshots';
import { SkillDefinitionReference } from './SkillDefinitionReference';
import { requirementLevels } from './skill-requirements';

export function ReviewDecision({
  organizationSlug,
  objectiveSlug,
  objective,
  userId,
  review,
  onSaved,
  onDecided,
  reload,
  Assistant,
  renderRequirement,
  focused = false,
}: {
  organizationSlug: string;
  objectiveSlug: string;
  objective: Objective;
  userId: string;
  review: Review;
  onSaved?: () => Promise<unknown>;
  onDecided?: (review: Review) => Promise<void>;
  reload: () => Promise<Review>;
  Assistant?: ReviewAssistant;
  renderRequirement?: (requirement: Requirement) => ReactNode;
  focused?: boolean;
}) {
  const [applying, setApplying] = useState(false);
  const { t } = useTranslation('objectiveReviews');
  const client = useQueryClient();
  const [snapshot, setSnapshot] = useState(review);
  const agreement =
    snapshot.agreementRequests.find((item) => item.id === snapshot.currentAgreementId) ??
    snapshot.agreementRequests.at(-1);
  const claim = snapshot.submissions.find((item) => item.id === snapshot.currentSubmissionId);
  const isAgreement = snapshot.status === 'AgreementPending';
  const earlierSubmissions = new Set(
    snapshot.submissions
      .filter((item) => item.agreementId === claim?.agreementId)
      .map((item) => item.id),
  );
  const retained = snapshot.decisions
    .filter((item) => earlierSubmissions.has(item.submissionId))
    .flatMap((source) =>
      source.findings
        .filter((finding) => finding.content.outcome === 'Demonstrated')
        .map((finding) => ({ finding, source })),
    );
  const form = useForm({
    defaultValues: {
      explanation: '',
      findings: [] as FindingDraft[],
      retainedFindingIds: retained.map((item) => item.finding.id),
      isAccepted: true,
    },
    onSubmit: async ({ value }) => {
      if (!value.explanation.trim()) return;
      try {
        await decide.mutateAsync(value);
      } catch {
        /* Keep the assessment draft alongside its operation error. */
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const changed =
    snapshot.version !== review.version || snapshot.assignmentVersion !== review.assignmentVersion;
  const decide = useMutation({
    mutationFn: (value: typeof values) =>
      isAgreement
        ? reviewApi.agree(organizationSlug, objectiveSlug, {
            requestId: agreement!.id,
            isAgreed: value.isAccepted,
            explanation: value.explanation,
            expectedVersion: snapshot.version,
            expectedAssignmentVersion: snapshot.assignmentVersion,
          })
        : reviewApi.decide(organizationSlug, objectiveSlug, {
            submissionId: claim!.id,
            ...value,
            expectedVersion: snapshot.version,
            expectedAssignmentVersion: snapshot.assignmentVersion,
          }),
    onSuccess: async (saved) => {
      form.reset();
      if (onDecided) await onDecided(saved);
      else await onSaved?.();
    },
    onError: (error) => {
      const status = 'status' in error ? error.status : undefined;
      if (status === 401 || status === 403 || status === 404)
        void client.invalidateQueries({
          queryKey: ['growth-review', userId, organizationSlug, objectiveSlug, 'workspace'],
        });
    },
    meta: { errorDisplay: 'inline' },
  });
  const requirements = agreement?.scope.requirements ?? [];
  const definitions = requirements.filter(
    (requirement, index) =>
      requirements.findIndex(
        (other) =>
          other.skillSlug === requirement.skillSlug && other.revision === requirement.revision,
      ) === index,
  );
  const sources = useQueries({
    queries: definitions.map((requirement) => ({
      queryKey: [
        'growth-review',
        userId,
        organizationSlug,
        objectiveSlug,
        'skill',
        requirement.skillSlug,
        requirement.revision,
      ],
      queryFn: () =>
        reviewApi.skill(
          organizationSlug,
          objectiveSlug,
          requirement.skillSlug,
          requirement.revision,
        ),
      meta: { errorDisplay: 'inline' },
    })),
  });
  const points = requirements
    .flatMap((requirement) => {
      const index = definitions.findIndex(
        (other) =>
          other.skillSlug === requirement.skillSlug && other.revision === requirement.revision,
      );
      const source = sources[index]?.data?.content;
      const levels = source
        ? requirementLevels(source.levels, requirement.levelKey, requirement.pointKey)
        : [];
      return levels.flatMap((level) =>
        level.points
          .filter((point) => !requirement.pointKey || point.key === requirement.pointKey)
          .map((point) => ({
            value: JSON.stringify({ ...requirement, levelKey: level.key, pointKey: point.key }),
            label: `${source?.name} · ${level.label} · ${point.description}`,
          })),
      );
    })
    .filter(
      (point, index, list) => list.findIndex((other) => other.value === point.value) === index,
    );
  const evidence = claim
    ? [
        { value: 'claim', label: t(($) => $.description) },
        ...claim.progress.flatMap((entry) => [
          ...(entry.notes.trim()
            ? [
                {
                  value: `${entry.key}:notes`,
                  label: t(($) => $.progressNotes, { notes: entry.notes }),
                },
              ]
            : []),
          ...entry.evidence.map((item, index) => ({
            value: `${entry.key}:${index}`,
            label: item.label || entry.notes,
          })),
        ]),
      ]
    : [];
  const stale =
    changed || (decide.error && 'status' in decide.error && decide.error.status === 409);
  const busy = decide.isPending || applying || !!stale;
  useUnsavedChanges(decide.isPending || !!values.explanation || !!values.findings.length);
  if (!agreement || (!isAgreement && !claim)) return null;
  const agreementDetails = (
    <AgreementDetails
      agreement={agreement}
      showTitle={!focused || agreement.scope.title !== objective.content.title}
      renderRequirement={
        renderRequirement ??
        ((requirement) => {
          const skill =
            sources[
              definitions.findIndex(
                (item) =>
                  item.skillSlug === requirement.skillSlug &&
                  item.revision === requirement.revision,
              )
            ];
          return (
            <SkillDefinitionReference
              requirement={requirement}
              source={skill?.error ? undefined : skill?.data?.content}
              loading={skill?.isPending ?? false}
              error={skill?.error ?? null}
            />
          );
        })
      }
    />
  );
  return (
    <section
      className={focused ? 'min-w-0 space-y-5' : 'space-y-5 rounded-lg border border-border p-4'}
    >
      <h3>{t(($) => (isAgreement ? $.submittedPlan : $.submittedClaim))}</h3>
      {focused && claim && !isAgreement ? (
        <>
          <ClaimSnapshot submission={claim} />
          <details className="rounded-lg border border-border p-3">
            <summary className="cursor-pointer font-medium">{t(($) => $.agreement)}</summary>
            <div className="mt-3">{agreementDetails}</div>
          </details>
        </>
      ) : (
        <>
          {agreementDetails}
          {claim && !isAgreement && <ClaimSnapshot submission={claim} />}
        </>
      )}
      <ErrorMessage error={decide.error ?? sources.find((source) => source.error)?.error ?? null} />
      {stale && (
        <div className="space-y-3">
          <p className="text-sm">{t(($) => $.changed)}</p>
          <Button
            variant="outline"
            disabled={decide.isPending}
            onClick={async () => {
              try {
                const fresh = await reload();
                setSnapshot(fresh);
                form.reset();
                decide.reset();
              } catch {
                /* The query reports refusal without discarding the assessment draft. */
              }
            }}
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $.discardReload)}
          </Button>
        </div>
      )}
      {!isAgreement && Assistant && (
        <Assistant
          organizationSlug={organizationSlug}
          userId={userId}
          objective={objective}
          scope={{ kind: 'assigned' }}
          sourceVersion={`${snapshot.version}:${snapshot.assignmentVersion}`}
          disabled={busy}
          onApplying={setApplying}
          onApplied={async (comment) => {
            if (comment !== null) form.setFieldValue('explanation', comment);
            await onSaved?.();
          }}
        />
      )}
      <form
        className="space-y-5"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field
          name="explanation"
          validators={{
            onSubmit: ({ value }) => (!value.trim() ? t(($) => $.required) : undefined),
          }}
        >
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.explanation)}
              rows={4}
              maxLength={16000}
              disabled={busy}
            />
          )}
        </form.Field>
        {!isAgreement && (
          <div className="space-y-4">
            <h4 className="font-medium">{t(($) => $.findings)}</h4>
            {!!points.length && (
              <RequirementFindings
                points={points}
                findings={values.findings}
                evidence={evidence}
                disabled={!!busy}
                onChange={(findings) => form.setFieldValue('findings', findings)}
              />
            )}
            {values.findings.map(
              (finding, index) =>
                !finding.requirement && (
                  <fieldset key={index} className="space-y-4 rounded-lg border border-border p-4">
                    <legend className="px-2 text-sm">
                      {t(($) => $.requirement)} {index + 1}
                    </legend>
                    <FieldSelect
                      label={t(($) => $.requirement)}
                      value={finding.requirement ? JSON.stringify(finding.requirement) : ''}
                      options={[{ value: '', label: t(($) => $.custom) }]}
                      disabled={busy}
                      onChange={(value) =>
                        form.setFieldValue(`findings[${index}]`, {
                          ...finding,
                          requirement: value ? JSON.parse(value) : null,
                          customRequirement: '',
                        })
                      }
                    />
                    {!finding.requirement && (
                      <form.Field name={`findings[${index}].customRequirement`}>
                        {(field) => (
                          <FormTextField
                            field={field}
                            label={t(($) => $.customDescription)}
                            disabled={busy}
                            maxLength={2000}
                          />
                        )}
                      </form.Field>
                    )}
                    <FieldSelect
                      label={t(($) => $.outcome)}
                      value={finding.outcome}
                      disabled={busy}
                      options={(['Demonstrated', 'Gap', 'NotAssessed'] as const).map((outcome) => ({
                        value: outcome,
                        label: t(($) => $[outcome]),
                      }))}
                      onChange={(value) => {
                        if (value === 'Demonstrated' || value === 'Gap' || value === 'NotAssessed')
                          form.setFieldValue(`findings[${index}].outcome`, value);
                      }}
                    />
                    <form.Field name={`findings[${index}].explanation`}>
                      {(field) => (
                        <FormTextField
                          field={field}
                          label={t(($) => $.findingExplanation)}
                          rows={3}
                          disabled={busy}
                          maxLength={16000}
                        />
                      )}
                    </form.Field>
                    <div className="space-y-3">
                      <p className="text-sm font-medium">{t(($) => $.evidence)}</p>
                      {!evidence.length && <p className="text-sm">{t(($) => $.noEvidence)}</p>}
                      {evidence.map((item) => (
                        <label key={item.value} className="flex items-start gap-3 text-sm">
                          <Checkbox
                            className="mt-1"
                            disabled={busy}
                            checked={finding.evidenceKeys.includes(item.value)}
                            onCheckedChange={(checked) =>
                              form.setFieldValue(
                                `findings[${index}].evidenceKeys`,
                                checked
                                  ? [...finding.evidenceKeys, item.value]
                                  : finding.evidenceKeys.filter((key) => key !== item.value),
                              )
                            }
                          />
                          <span className="min-w-0 wrap-break-word">{item.label}</span>
                        </label>
                      ))}
                    </div>
                    <Button
                      variant="outline"
                      size="sm"
                      disabled={busy}
                      onClick={() =>
                        form.setFieldValue(
                          'findings',
                          values.findings.filter((_, position) => position !== index),
                        )
                      }
                    >
                      <Trash2Icon aria-hidden="true" />
                      {t(($) => $.removeFinding)}
                    </Button>
                  </fieldset>
                ),
            )}
            <Button
              variant="outline"
              disabled={busy || values.findings.length >= 100}
              onClick={() =>
                form.setFieldValue('findings', [
                  ...values.findings,
                  {
                    requirement: null,
                    customRequirement: '',
                    outcome: 'NotAssessed',
                    explanation: '',
                    evidenceKeys: [],
                  },
                ])
              }
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $.addFinding)}
            </Button>
            {!!retained.length && (
              <fieldset className="space-y-3">
                <legend className="mb-3 font-medium">{t(($) => $.retained)}</legend>
                {retained.map(({ finding, source }) => (
                  <label key={finding.id} className="flex items-start gap-3 text-sm">
                    <Checkbox
                      className="mt-1"
                      disabled={busy}
                      checked={values.retainedFindingIds.includes(finding.id)}
                      onCheckedChange={(checked) =>
                        form.setFieldValue(
                          'retainedFindingIds',
                          checked
                            ? [...values.retainedFindingIds, finding.id]
                            : values.retainedFindingIds.filter((id) => id !== finding.id),
                        )
                      }
                    />
                    <span className="min-w-0 wrap-break-word">
                      {finding.content.explanation} · {source.decidedBy.displayName}
                    </span>
                  </label>
                ))}
              </fieldset>
            )}
          </div>
        )}
        <div className="flex flex-wrap gap-2">
          <Button
            type="submit"
            disabled={busy || !values.explanation.trim()}
            onClick={() => form.setFieldValue('isAccepted', true)}
          >
            <CheckIcon aria-hidden="true" />
            {t(($) => (isAgreement ? $.agree : $.accept))}
          </Button>
          <Button
            variant="outline"
            disabled={busy || !values.explanation.trim()}
            onClick={() => {
              form.setFieldValue('isAccepted', false);
              void form.handleSubmit();
            }}
          >
            <CornerDownLeftIcon aria-hidden="true" />
            {t(($) => $.return)}
          </Button>
        </div>
      </form>
    </section>
  );
}

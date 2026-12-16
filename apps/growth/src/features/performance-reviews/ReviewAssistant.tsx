import { useEffect, useState } from 'react';
import { SparklesIcon } from 'lucide-react';
import { AssistantPanel } from '@umbrine/assistant';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import type { DraftProposal } from './assistance-api';
import type { Review } from './api';
import { PriorSourceLine } from './ReviewReuse';
import { useReviewAssistance, type ReviewAssistanceProps } from './useReviewAssistance';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function ReviewAssistant(
  props: ReviewAssistanceProps & { onApplying: (value: boolean) => void },
) {
  const { t } = useTranslation('performanceReviews');
  const [open, setOpen] = useState(false);
  const [activated, setActivated] = useState(false);
  return (
    <div className="space-y-4">
      <Button
        variant="outline"
        aria-expanded={open}
        onClick={() => {
          setActivated(true);
          setOpen((value) => !value);
        }}
      >
        <SparklesIcon aria-hidden="true" />
        {t(($) => $.assistant)}
      </Button>
      {activated && (
        <div hidden={!open}>
          <Session {...props} />
        </div>
      )}
    </div>
  );
}
function Session({
  organizationSlug,
  userId,
  review,
  kind,
  participantId,
  disabled,
  onApplied,
  onApplying,
}: Parameters<typeof ReviewAssistant>[0]) {
  const { t } = useTranslation('performanceReviews');
  const { status, latest, conversation, send, apply, discard, blocked, startFresh } =
    useReviewAssistance({
      organizationSlug,
      userId,
      review,
      kind,
      participantId,
      disabled,
      onApplied,
    });
  useEffect(() => {
    onApplying(apply.isPending);
    return () => onApplying(false);
  }, [apply.isPending, onApplying]);
  useUnsavedChanges(send.isPending || apply.isPending || discard.isPending);
  return (
    <div className="space-y-3">
      <ErrorMessage error={status.error ?? latest.error} />
      <AssistantPanel
        allowEmptyInitialInstruction
        available={status.data?.isConfigured ?? false}
        messages={(conversation?.messages ?? []).map((message) => ({
          ...message,
          content: message.proposal ? (
            <ProposalContent proposal={message.proposal} review={review} />
          ) : undefined,
        }))}
        proposal={
          conversation?.proposal ? (
            <ProposalContent proposal={conversation.proposal} review={review} />
          ) : undefined
        }
        pending={send.isPending || apply.isPending || discard.isPending}
        error={send.error ?? apply.error ?? discard.error}
        reviewing={conversation?.status === 'review'}
        stale={conversation?.isStale ?? false}
        blocked={blocked}
        onSend={(instruction) =>
          send.mutateAsync(
            instruction.trim() ||
              t(($) =>
                kind === 'Consolidation'
                  ? $.draftConsolidationInstruction
                  : kind === 'Contribution'
                    ? $.draftContributionInstruction
                    : $.draftPreparationInstruction,
              ),
          )
        }
        onApply={() => apply.mutate()}
        onDiscard={() => discard.mutate()}
        onStartFresh={startFresh}
      />
    </div>
  );
}
function ProposalContent({ proposal, review }: { proposal: DraftProposal; review: Review }) {
  const { t } = useTranslation('performanceReviews');
  return (
    <div className="space-y-4">
      {proposal.preparation && (
        <>
          <h3>{proposal.preparation.title}</h3>
          <p className="whitespace-pre-wrap">{proposal.preparation.reason}</p>
          <ul>
            {proposal.preparation.stages.map((stage) => (
              <li key={stage.key}>
                {stage.name} · {stage.participants.length} {t(($) => $.participants)}
              </li>
            ))}
          </ul>
          <ul>
            {proposal.preparation.skills.map((skill) => (
              <li key={skill.skillSlug}>
                {review.skills.find((s) => s.skillSlug === skill.skillSlug)?.name ??
                  skill.skillSlug}{' '}
                · {skill.targetLevelKey}
              </li>
            ))}
          </ul>
        </>
      )}
      {proposal.contribution && (
        <>
          <p className="whitespace-pre-wrap">{proposal.contribution.overallConclusion}</p>
          {proposal.contribution.skills.map((finding) => {
            const scope = review.skills.find((s) => s.skillSlug === finding.skillSlug);
            const level =
              scope?.rubric.levels.find((item) => item.key === finding.levelKey)?.label ??
              finding.levelKey;
            const reuse = finding.basis === 'NewAssessment' ? undefined : finding.basis;
            return (
              <section key={finding.skillSlug}>
                <h3>{scope?.name}</h3>
                <p className="text-sm">
                  {t(($) => $[finding.outcome])}
                  {level && ` · ${level}`}
                  {reuse && ` · ${t(($) => $[reuse])}`}
                </p>
                <PriorSourceLine sources={review.sources} priorSourceId={finding.priorSourceId} />
                <p className="whitespace-pre-wrap text-sm">{finding.narrative}</p>
              </section>
            );
          })}
        </>
      )}
      <ul className="space-y-2">
        {proposal.verificationQuestions.map((question, index) => (
          <li key={index} className="text-sm">
            {question}
          </li>
        ))}
      </ul>
    </div>
  );
}

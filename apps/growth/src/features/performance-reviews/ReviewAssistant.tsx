import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { SparklesIcon } from 'lucide-react';
import { AssistantPanel } from '@umbrine/assistant';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  reviewAssistanceApi,
  type AssistanceKind,
  type DraftProposal,
  type Conversation,
} from './assistance-api';
import type { Review } from './api';
import { reviewRefused } from './query-keys';

export function ReviewAssistant(props: {
  organizationSlug: string;
  userId: string;
  review: Review;
  kind: AssistanceKind;
  participantId?: string;
  disabled: boolean;
  onApplied: (review: Review) => Promise<unknown>;
}) {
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
}: Parameters<typeof ReviewAssistant>[0]) {
  const { t } = useTranslation('performanceReviews');
  const client = useQueryClient();
  const [fresh, setFresh] = useState(false);
  const key = [
    'growth-performance-assistance',
    userId,
    organizationSlug,
    review.id,
    kind,
    participantId,
  ];
  const editVersion = participantId
    ? review.participants.find((p) => p.id === participantId)?.version
    : kind === 'Consolidation'
      ? review.consolidation?.version
      : review.version;
  const latestKey = [...key, 'latest', review.version, editVersion];
  const status = useQuery({
    queryKey: [...key, 'status'],
    queryFn: () => reviewAssistanceApi.status(organizationSlug, review.id),
    refetchOnMount: 'always',
    meta: { errorDisplay: 'inline' },
  });
  const latest = useQuery({
    queryKey: latestKey,
    queryFn: () => reviewAssistanceApi.latest(organizationSlug, review.id, kind, participantId),
    refetchOnMount: 'always',
    meta: { errorDisplay: 'inline' },
  });
  useEffect(() => {
    if (status.error) void reviewRefused(client, userId, organizationSlug, review.id, status.error);
    if (latest.error) void reviewRefused(client, userId, organizationSlug, review.id, latest.error);
  }, [client, userId, organizationSlug, review.id, status.error, latest.error]);
  const denied = [status.error, latest.error].some(
    (error) => error && 'status' in error && [401, 403, 404].includes(Number(error.status)),
  );
  const conversation = fresh || denied || !latest.isFetchedAfterMount ? null : latest.data;
  const accept = async (result: Conversation) => {
    client.setQueryData(latestKey, result);
    setFresh(false);
  };
  const send = useMutation({
    mutationFn: (instruction: string) =>
      conversation?.status === 'review'
        ? reviewAssistanceApi.refine(organizationSlug, review.id, conversation.id, {
            expectedVersion: conversation.version,
            instruction,
          })
        : reviewAssistanceApi.generate(organizationSlug, review.id, {
            kind,
            participantId: participantId ?? null,
            instruction,
            expectedReviewVersion: review.version,
          }),
    onSuccess: accept,
    meta: { errorDisplay: 'inline' },
    onError: (error) => reviewRefused(client, userId, organizationSlug, review.id, error),
  });
  const apply = useMutation({
    mutationFn: () => {
      if (!conversation) throw new Error('No proposal is available to apply.');

      return reviewAssistanceApi.adopt(organizationSlug, review.id, conversation.id, {
        expectedVersion: conversation.version,
        expectedReviewVersion: review.version,
      });
    },
    onSuccess: async (result) => {
      await onApplied(result);
      await client.invalidateQueries({ queryKey: key });
    },
    meta: { errorDisplay: 'inline' },
    onError: (error) => reviewRefused(client, userId, organizationSlug, review.id, error),
  });
  const discard = useMutation({
    mutationFn: () => {
      if (!conversation) throw new Error('No proposal is available to discard.');

      return reviewAssistanceApi.discard(
        organizationSlug,
        review.id,
        conversation.id,
        conversation.version,
      );
    },
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: key });
    },
    meta: { errorDisplay: 'inline' },
    onError: (error) => reviewRefused(client, userId, organizationSlug, review.id, error),
  });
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
        blocked={disabled || denied || latest.isFetching || status.isFetching}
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
        onStartFresh={() => {
          setFresh(true);
          send.reset();
          apply.reset();
          discard.reset();
        }}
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
          {proposal.contribution.skills.map((finding) => (
            <section key={finding.skillSlug}>
              <h3>{review.skills.find((s) => s.skillSlug === finding.skillSlug)?.name}</h3>
              <p className="text-sm">
                {t(($) => $[finding.outcome])} · {finding.levelKey}
              </p>
              <p className="whitespace-pre-wrap text-sm">{finding.narrative}</p>
            </section>
          ))}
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

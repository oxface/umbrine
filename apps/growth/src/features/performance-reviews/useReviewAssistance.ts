import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { reviewAssistanceApi, type AssistanceKind, type Conversation } from './assistance-api';
import type { Review } from './api';
import { reviewRefused } from './query-keys';
export type ReviewAssistanceProps = {
  organizationSlug: string;
  userId: string;
  review: Review;
  kind: AssistanceKind;
  participantId?: string;
  disabled: boolean;
  onApplied: (review: Review) => Promise<unknown>;
};
export function useReviewAssistance({
  organizationSlug,
  userId,
  review,
  kind,
  participantId,
  disabled,
  onApplied,
}: ReviewAssistanceProps) {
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
    : kind === 'Consolidation' || kind === 'ConsolidationCoverage'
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
    queryFn: async () =>
      (await reviewAssistanceApi.latest(organizationSlug, review.id, kind, participantId)) ?? null,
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
    onError: (error) => {
      void reviewRefused(client, userId, organizationSlug, review.id, error);
      // A failed turn is retained with a new version; refetch so the next send uses it.
      void client.invalidateQueries({ queryKey: latestKey });
    },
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
  return {
    status,
    latest,
    conversation,
    send,
    apply,
    discard,
    blocked: disabled || denied || latest.isFetching || status.isFetching,
    startFresh: () => {
      setFresh(true);
      send.reset();
      apply.reset();
      discard.reset();
    },
  };
}

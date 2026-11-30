import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import {
  handbookApi,
  type CreateHandbookPage,
  type HandbookPageDraft,
  type PublishHandbookPage,
  type RequestHandbookDraftReview,
  type ReturnHandbookDraftReview,
  type SaveHandbookPageDraft,
} from './api';

const inlineErrors = { errorDisplay: 'inline' } as const;

export function handbookAuthoringQueryKey(userId: string, organizationSlug: string) {
  return ['handbook-authoring', userId, organizationSlug];
}

export function useHandbookCatalogue(organizationSlug: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: handbookAuthoringQueryKey(user.id, organizationSlug),
    queryFn: () => handbookApi.catalogue(organizationSlug),
    retry: false,
    meta: inlineErrors,
  });
}

export function useHandbookReviewPublishers(organizationSlug: string, enabled: boolean) {
  const { user } = useAccount();
  return useQuery({
    queryKey: ['handbook-review-publishers', user.id, organizationSlug],
    queryFn: () => handbookApi.reviewPublishers(organizationSlug),
    enabled,
    retry: false,
    meta: inlineErrors,
  });
}

export function useCreateHandbookPage(organizationSlug: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateHandbookPage) => handbookApi.create(organizationSlug, body),
    meta: inlineErrors,
    onSuccess: async (page) => {
      const key = handbookAuthoringQueryKey(user.id, organizationSlug);
      client.setQueryData([...key, page.slug], page);
      await client.invalidateQueries({ queryKey: key, exact: true });
    },
  });
}

export function useHandbookDraft(organizationSlug: string, pageSlug: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  const catalogue = handbookAuthoringQueryKey(user.id, organizationSlug);
  const key = [...catalogue, pageSlug];
  const load = () => handbookApi.draft(organizationSlug, pageSlug);
  const draft = useQuery({ queryKey: key, queryFn: load, meta: inlineErrors });
  async function accept(result: HandbookPageDraft) {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData(key, result);
    await client.invalidateQueries({ queryKey: catalogue, exact: true });
  }

  async function refreshStaleReview(error: Error) {
    if (error instanceof ApiError && error.status === 409)
      await client.invalidateQueries({ queryKey: catalogue });
  }

  const save = useMutation({
    mutationFn: (body: SaveHandbookPageDraft) => handbookApi.save(organizationSlug, pageSlug, body),
    onSuccess: accept,
    meta: inlineErrors,
  });
  const publish = useMutation({
    mutationFn: (body: PublishHandbookPage) =>
      handbookApi.publish(organizationSlug, pageSlug, body),
    onSuccess: accept,
    meta: inlineErrors,
  });
  const reload = useMutation({ mutationFn: load, onSuccess: accept, meta: inlineErrors });
  const requestReview = useMutation({
    mutationFn: (body: RequestHandbookDraftReview) =>
      handbookApi.requestReview(organizationSlug, pageSlug, body),
    onSuccess: accept,
    onError: refreshStaleReview,
    meta: inlineErrors,
  });
  const returnReview = useMutation({
    mutationFn: (body: ReturnHandbookDraftReview) =>
      handbookApi.returnReview(organizationSlug, pageSlug, body),
    onSuccess: accept,
    onError: refreshStaleReview,
    meta: inlineErrors,
  });

  return { draft, save, publish, reload, requestReview, returnReview };
}

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount, useSession } from '@umbrine/auth';
import {
  handbookApi,
  type CreateHandbookPage,
  type HandbookPageDraft,
  type PublishHandbookPage,
  type SaveHandbookPageDraft,
} from './api';

const inlineErrors = { errorDisplay: 'inline' } as const;

export function handbookAuthoringQueryKey(userId: string, organizationSlug: string) {
  return ['handbook-authoring', userId, organizationSlug];
}

export function useHandbookNavigationAccess(organizationSlug: string) {
  const session = useSession();
  const permissions = useQuery({
    queryKey: ['permissions', session.data?.user.id, organizationSlug],
    queryFn: () => handbookApi.permissions(organizationSlug),
    enabled: session.isSuccess,
    meta: inlineErrors,
  });

  return (
    !permissions.isError &&
    permissions.data?.some(
      (permission) =>
        permission === 'handbook.pages.manage-drafts' || permission === 'handbook.pages.publish',
    ) === true
  );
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

  return { draft, save, publish, reload };
}

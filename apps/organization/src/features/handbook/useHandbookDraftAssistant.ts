import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { handbookApi, type DraftHandbookMarkdown } from './api';
import { handbookAuthoringQueryKey } from './useHandbookAuthoring';

const inline = { errorDisplay: 'inline' } as const;

export function useHandbookDraftAssistant(
  organizationSlug: string,
  pageSlug: string,
  open: boolean,
) {
  const { user } = useAccount();
  const cache = useQueryClient();
  const key = ['handbook-draft-assistant', user.id, organizationSlug, pageSlug];
  const workspace = useQuery({
    queryKey: key,
    queryFn: () => handbookApi.assistant(organizationSlug, pageSlug),
    enabled: open,
    retry: false,
    meta: inline,
  });
  const send = useMutation({
    mutationFn: (request: DraftHandbookMarkdown) =>
      handbookApi.sendInstruction(organizationSlug, pageSlug, request),
    onSuccess: async (result) => {
      await cache.cancelQueries({ queryKey: key });
      cache.setQueryData(key, result);
    },
    onError: async (error) => {
      if (!(error instanceof ApiError) || error.status !== 409) return;
      await Promise.all([
        cache.invalidateQueries({ queryKey: key, exact: true }),
        cache.invalidateQueries({
          queryKey: [...handbookAuthoringQueryKey(user.id, organizationSlug), pageSlug],
          exact: true,
        }),
      ]);
    },
    meta: inline,
  });

  return { workspace, send };
}

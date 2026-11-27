import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { participationApi, type CancelProject, type CompleteProject } from './participation-api';
import { assignmentsKey } from './useProjectAssignments';
import { catalogueKey } from './useProjectCatalogue';

const inline = { errorDisplay: 'inline' } as const;

export function usePreviewProjectEnding(organizationSlug: string, projectId: string) {
  return useMutation({
    mutationFn: (endsOn: string) => participationApi.ending(organizationSlug, projectId, endsOn),
    meta: inline,
  });
}

export function useEndProject(organizationSlug: string, projectId: string) {
  const { user } = useAccount();
  const cache = useQueryClient();
  return useMutation({
    mutationFn: (body: CompleteProject | CancelProject) =>
      'reason' in body
        ? participationApi.cancel(organizationSlug, projectId, body)
        : participationApi.complete(organizationSlug, projectId, body),
    onSuccess: () =>
      Promise.all([
        cache.invalidateQueries({ queryKey: catalogueKey(user.id, organizationSlug) }),
        cache.invalidateQueries({ queryKey: assignmentsKey(user.id, organizationSlug, projectId) }),
      ]),
    meta: inline,
  });
}

export function useCloseCustomerAccount(organizationSlug: string, accountId: string) {
  const { user } = useAccount();
  const cache = useQueryClient();
  return useMutation({
    mutationFn: () => participationApi.closeAccount(organizationSlug, accountId),
    onSuccess: () => cache.invalidateQueries({ queryKey: catalogueKey(user.id, organizationSlug) }),
    meta: inline,
  });
}

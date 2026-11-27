import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { teamsApi } from './api';

const inlineErrors = { errorDisplay: 'inline' } as const;

function useTeamsKey(organizationSlug: string) {
  const { user } = useAccount();
  return ['project-teams', user.id, organizationSlug] as const;
}

export function useTeams(organizationSlug: string, enabled = true) {
  return useQuery({
    queryKey: [...useTeamsKey(organizationSlug), 'list'],
    queryFn: () => teamsApi.list(organizationSlug),
    enabled,
    retry: false,
    meta: inlineErrors,
  });
}

export function useTeam(organizationSlug: string, teamId: string, enabled = true) {
  return useQuery({
    queryKey: [...useTeamsKey(organizationSlug), 'detail', teamId],
    queryFn: () => teamsApi.get(organizationSlug, teamId),
    enabled,
    retry: false,
    meta: inlineErrors,
  });
}

export function useTeamsForProject(organizationSlug: string, projectId: string) {
  return useQuery({
    queryKey: [...useTeamsKey(organizationSlug), 'project', projectId],
    queryFn: () => teamsApi.listForProject(organizationSlug, projectId),
    retry: false,
    meta: inlineErrors,
  });
}

export function useTeamMutation<T>(
  organizationSlug: string,
  mutationFn: (value: string) => Promise<T>,
) {
  const client = useQueryClient();
  const queryKey = useTeamsKey(organizationSlug);
  const refresh = () => client.invalidateQueries({ queryKey });

  return useMutation({
    mutationFn,
    onSuccess: refresh,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return refresh();
    },
    meta: inlineErrors,
  });
}

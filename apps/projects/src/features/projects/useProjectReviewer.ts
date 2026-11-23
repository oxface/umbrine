import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { projectsApi, type ConfigureProjectTimeReportReviewer } from './api';

const inlineErrors = { errorDisplay: 'inline' } as const;

function reviewerKey(userId: string, organizationSlug: string, projectId: string) {
  return ['project-reviewer', userId, organizationSlug, projectId];
}

export function useProjectReviewer(organizationSlug: string, projectId: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: reviewerKey(user.id, organizationSlug, projectId),
    queryFn: () => projectsApi.timeReportReviewer(organizationSlug, projectId),
    retry: false,
    meta: inlineErrors,
  });
}

export function useProjectReviewerCandidates(organizationSlug: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: ['project-reviewer-candidates', user.id, organizationSlug],
    queryFn: () => projectsApi.reviewerCandidates(organizationSlug),
    retry: false,
    meta: inlineErrors,
  });
}

export function useConfigureProjectReviewer(organizationSlug: string, projectId: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  const queryKey = reviewerKey(user.id, organizationSlug, projectId);
  return useMutation({
    mutationFn: (body: ConfigureProjectTimeReportReviewer) =>
      projectsApi.configureTimeReportReviewer(organizationSlug, projectId, body),
    onSuccess: async (reviewer) => {
      await client.cancelQueries({ queryKey });
      client.setQueryData(queryKey, reviewer);
      await client.invalidateQueries({ queryKey });
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409)
        return client.invalidateQueries({ queryKey });
    },
    meta: inlineErrors,
  });
}

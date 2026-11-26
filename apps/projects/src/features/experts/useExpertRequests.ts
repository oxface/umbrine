import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { expertsApi, type ExpertCriteria } from './api';

const inlineErrors = { errorDisplay: 'inline' } as const;

function useExpertRequestsKey(organizationSlug: string) {
  const { user } = useAccount();
  return ['expert-requests', user.id, organizationSlug] as const;
}

export function useExpertRequests(organizationSlug: string) {
  return useQuery({
    queryKey: [...useExpertRequestsKey(organizationSlug), 'list'],
    queryFn: () => expertsApi.requests(organizationSlug),
    retry: false,
    meta: inlineErrors,
  });
}

export function useExpertRequest(organizationSlug: string, id: string) {
  return useQuery({
    queryKey: [...useExpertRequestsKey(organizationSlug), id],
    queryFn: () => expertsApi.request(organizationSlug, id),
    retry: false,
    meta: inlineErrors,
  });
}

export type CandidateSearch = { criteria: ExpertCriteria } | { nameOrSkill: string };

export function useExpertCandidates(organizationSlug: string, search: CandidateSearch | null) {
  const key = useExpertRequestsKey(organizationSlug);
  return useQuery({
    queryKey: ['expert-candidates', ...key.slice(1), search],
    queryFn: () =>
      search && 'criteria' in search
        ? expertsApi.matches(organizationSlug, search.criteria)
        : expertsApi.candidates(organizationSlug, search?.nameOrSkill ?? ''),
    enabled: search !== null,
    retry: false,
    meta: inlineErrors,
  });
}

export function useExpertScheduleContext(
  organizationSlug: string,
  personIds: string[],
  startsOn: string,
  endsOn: string,
) {
  const key = useExpertRequestsKey(organizationSlug);
  const sortedIds = [...personIds].sort();
  return useQuery({
    queryKey: [...key, 'schedule-context', sortedIds, startsOn, endsOn],
    queryFn: () => expertsApi.scheduleContext(organizationSlug, sortedIds, startsOn, endsOn),
    enabled: sortedIds.length > 0 && startsOn.length > 0 && endsOn >= startsOn,
    retry: false,
    meta: inlineErrors,
  });
}

export function useExpertTechnologySuggestions(organizationSlug: string, technologies: string[]) {
  const key = useExpertRequestsKey(organizationSlug);
  return useQuery({
    queryKey: ['expert-technology-suggestions', ...key.slice(1), technologies],
    queryFn: () => expertsApi.technologySuggestions(organizationSlug, technologies),
    enabled: technologies.length > 0,
    retry: false,
    meta: inlineErrors,
  });
}

export function useExpertRequestMutation<TInput, TResult>(
  organizationSlug: string,
  mutationFn: (input: TInput) => Promise<TResult>,
) {
  const client = useQueryClient();
  const queryKey = useExpertRequestsKey(organizationSlug);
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

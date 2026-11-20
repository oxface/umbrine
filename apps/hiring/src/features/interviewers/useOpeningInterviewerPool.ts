import { useState } from 'react';
import { useQuery, useMutation, useQueryClient, useInfiniteQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { interviewersApi, type InterviewerPool } from './api';
export function useOpeningInterviewerPool(
  organizationSlug: string,
  openingSlug: string,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const [search, setSearch] = useState('');
  const debounced = useDebouncedValue(search, 300);
  const key = ['opening-interviewer-pool', account.user.id, organizationSlug, openingSlug];
  const query = useQuery({
    queryKey: key,
    queryFn: () => interviewersApi.getPool(organizationSlug, openingSlug),
    refetchInterval: 10000,
    meta: { errorDisplay: 'inline' },
  });
  const candidates = useInfiniteQuery({
    queryKey: ['interviewer-candidates', account.user.id, organizationSlug, openingSlug, debounced],
    initialPageParam: 0,
    queryFn: ({ pageParam }) =>
      interviewersApi.candidates(organizationSlug, openingSlug, {
        pageIndex: pageParam,
        pageSize: 25,
        search: debounced,
      }),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    enabled: canMaintain,
    meta: { errorDisplay: 'inline' },
  });
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (request: { expectedVersion: InterviewerPool['version']; personIds: string[] }) =>
      interviewersApi.savePool(organizationSlug, openingSlug, request),
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey: key });
      client.setQueryData(key, result);
      await Promise.all([
        client.invalidateQueries({
          queryKey: ['interview-preparation', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['opening-history', account.user.id, organizationSlug, openingSlug],
        }),
        client.invalidateQueries({
          queryKey: ['interviewer-candidates', account.user.id, organizationSlug, openingSlug],
        }),
      ]);
    },
    onError: () => client.invalidateQueries({ queryKey: key }),
  });
  return { query, candidates, save, search, setSearch };
}

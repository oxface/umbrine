import { useState } from 'react';
import { useInfiniteQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { roadmapApi } from './api';

export function useRoadmapOptions(organizationSlug: string, kind: 'skills' | 'profiles') {
  const account = useAccount();
  const [input, setSearch] = useState('');
  const search = useDebouncedValue(input, 200);
  const query = useInfiniteQuery({
    queryKey: ['roadmap-options', account.user.id, organizationSlug, kind, search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => roadmapApi[kind](organizationSlug, search, pageParam),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  return {
    input,
    search,
    setSearch,
    query,
    items: input === search ? (query.data?.pages.flatMap((page) => page.items) ?? []) : [],
    field: {
      onSearch: setSearch,
      loading: query.isFetching || input !== search,
      hasMore: query.hasNextPage,
      onLoadMore: () => {
        void query.fetchNextPage();
      },
      error: query.error,
      onRetry: () => {
        void query.refetch();
      },
    },
  };
}

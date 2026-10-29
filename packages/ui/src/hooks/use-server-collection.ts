import { useEffect, useState } from 'react';
import type { SortingState } from '@tanstack/react-table';

export type ServerPage = { pageIndex: number; pageSize: number };

// Server queries own rows and totalCount; never sort/slice a returned page in the browser.
export function useServerCollection(defaultSort = 'name') {
  const [page, setPage] = useState<ServerPage>({ pageIndex: 0, pageSize: 25 });
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [sorting, setSorting] = useState<SortingState>([{ id: defaultSort, desc: false }]);
  const [state, setState] = useState('');
  useEffect(() => {
    const timeout = window.setTimeout(() => {
      setDebouncedSearch(search);
      setPage((current) => ({ ...current, pageIndex: 0 }));
    }, 300);
    return () => window.clearTimeout(timeout);
  }, [search]);
  const resetPage = () => setPage((current) => ({ ...current, pageIndex: 0 }));
  return {
    page,
    search,
    setSearch,
    sorting,
    state,
    query: {
      ...page,
      search: debouncedSearch,
      state,
      sort: sorting[0]?.id ?? defaultSort,
      descending: sorting[0]?.desc ?? false,
    },
    setState: (value: string) => {
      setState(value);
      resetPage();
    },
    setSorting: (updater: SortingState | ((previous: SortingState) => SortingState)) => {
      setSorting(updater);
      resetPage();
    },
    setPageIndex: (pageIndex: number) => setPage((previous) => ({ ...previous, pageIndex })),
    setPageSize: (pageSize: number) => setPage({ pageIndex: 0, pageSize }),
  };
}

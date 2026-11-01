import { useState } from 'react';
import { useInfiniteQuery, useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { openingTypesApi, type OpeningType } from '../../opening-types/api';
import type { components } from '@umbrine/api-client/schema';
type Summary = components['schemas']['OpeningTypeSummary'];
export function useOpeningTypePicker(organizationSlug: string, disabled: boolean) {
  const account = useAccount();
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 300);
  const [candidate, setCandidate] = useState<Summary | null>(null);
  const [revisionNumber, setRevisionNumber] = useState('');
  const typesQuery = useInfiniteQuery({
    queryKey: ['opening-type-picker', account.user.id, organizationSlug, search],
    initialPageParam: 0,
    enabled: !disabled,
    queryFn: ({ pageParam }) =>
      openingTypesApi.list(organizationSlug, {
        pageIndex: pageParam,
        pageSize: 25,
        search,
        state: '',
        sort: 'name',
        descending: false,
      }),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  const typeDetailsQuery = useQuery({
    queryKey: ['opening-type', account.user.id, organizationSlug, candidate?.slug],
    queryFn: () => openingTypesApi.get(organizationSlug, candidate!.slug),
    enabled: !!candidate,
    meta: { errorDisplay: 'inline' },
  });
  const revisions: { number: number | string }[] = [
    typeDetailsQuery.data?.draft,
    ...(typeDetailsQuery.data?.publishedRevisions ?? []),
  ].filter((x): x is NonNullable<typeof x> => !!x);
  const selectedRevision =
    revisionNumber ||
    String(
      (typeDetailsQuery.data as OpeningType | undefined)?.draft?.number ??
        typeDetailsQuery.data?.published?.number ??
        '',
    );
  const revisionPreviewQuery = useQuery({
    queryKey: [
      'opening-type-revision',
      account.user.id,
      organizationSlug,
      candidate?.slug,
      selectedRevision,
    ],
    queryFn: () =>
      openingTypesApi.getRevision(organizationSlug, candidate!.slug, Number(selectedRevision)),
    enabled: !!candidate && !!selectedRevision,
    meta: { errorDisplay: 'inline' },
  });
  return {
    input,
    setInput,
    candidate,
    setCandidate,
    setRevisionNumber,
    selectedRevision,
    typesQuery,
    typeDetailsQuery,
    revisionPreviewQuery,
    revisions,
  };
}

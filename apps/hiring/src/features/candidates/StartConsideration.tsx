import { useState } from 'react';
import { useInfiniteQuery, useMutation } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import {
  Combobox,
  ComboboxInput,
  ComboboxContent,
  ComboboxList,
  ComboboxItem,
  ComboboxEmpty,
} from '@umbrine/ui/components/combobox';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { PlusIcon, RotateCcwIcon } from 'lucide-react';
import { openingsApi } from '../openings/api';
import { considerationsApi } from '../considerations/api';
import type { components } from '@umbrine/api-client/schema';
type Opening = components['schemas']['OpeningSummary'];
export function StartConsideration({
  organizationSlug,
  candidateSlug,
  disabled,
}: {
  organizationSlug: string;
  candidateSlug: string;
  disabled: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const navigate = useNavigate();
  const list = useServerCollection();
  const [includeBackgroundNotes, setIncludeBackgroundNotes] = useState(false);
  const [selected, setSelected] = useState<Opening | null>(null);
  const query = useInfiniteQuery({
    queryKey: ['candidate-opening-options', account.user.id, organizationSlug, list.query.search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) =>
      openingsApi.list(organizationSlug, { ...list.query, pageIndex: pageParam }),
    getNextPageParam: (last) =>
      (Number(last.pageIndex) + 1) * Number(last.pageSize) < Number(last.totalCount)
        ? Number(last.pageIndex) + 1
        : undefined,
    enabled: !disabled,
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      considerationsApi.create(organizationSlug, {
        candidateSlug,
        openingSlug: selected!.slug,
        includeBackgroundNotes,
      }),
    onSuccess: (result) =>
      navigate({
        to: '/organizations/$organizationSlug/considerations/$considerationSlug',
        params: { organizationSlug, considerationSlug: result.slug },
      }),
  });
  return (
    <div className="grid min-w-0 gap-3 rounded-xl border border-border bg-card p-5">
      <h2 className="m-0 text-base font-semibold">{t(($) => $['cases.addToOpening'])}</h2>
      <Combobox<Opening>
        items={query.data?.pages.flatMap((page) => page.items) ?? []}
        filter={null}
        value={selected}
        inputValue={list.search}
        itemToStringLabel={(item) => item.name || t(($) => $['openings.untitled'])}
        isItemEqualToValue={(a, b) => a.slug === b.slug}
        disabled={disabled || create.isPending}
        onInputValueChange={(value, details) => {
          if (details.reason === 'input-change') {
            list.setSearch(value);
            setSelected(null);
          }
        }}
        onValueChange={(item) => {
          setSelected(item);
          list.setSearch(item?.name ?? '');
        }}
      >
        <ComboboxInput aria-label={t(($) => $['cases.pickOpening'])} />
        <ComboboxContent>
          <ComboboxEmpty>{t(($) => $['openings.empty'])}</ComboboxEmpty>
          <ComboboxList>
            {(item: Opening) => (
              <ComboboxItem key={item.slug} value={item}>
                {item.code && <span className="text-muted-foreground">{item.code} · </span>}
                {item.name || t(($) => $['openings.untitled'])}
              </ComboboxItem>
            )}
          </ComboboxList>
          {query.hasNextPage && (
            <Button
              variant="outline"
              disabled={query.isFetchingNextPage}
              onClick={() => void query.fetchNextPage()}
            >
              <RotateCcwIcon aria-hidden="true" />
              {t(($) => $['cases.moreOpenings'])}
            </Button>
          )}
        </ComboboxContent>
      </Combobox>
      <label className="flex items-center gap-2 text-sm">
        <Checkbox
          checked={includeBackgroundNotes}
          onCheckedChange={(value) => setIncludeBackgroundNotes(value === true)}
        />
        {t(($) => $['cases.includeBackgroundNotes'])}
      </label>
      <Button
        className="justify-self-start"
        disabled={!selected || disabled || create.isPending}
        onClick={() => create.mutate()}
      >
        <PlusIcon aria-hidden="true" />
        {t(($) => $['cases.create'])}
      </Button>
      <ErrorMessage error={query.error ?? create.error} />
    </div>
  );
}

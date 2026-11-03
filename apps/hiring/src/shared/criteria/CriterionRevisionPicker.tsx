import { defaultRevisionNumber } from '../revisions/defaultRevision';
import { useEffect, useId, useState } from 'react';
import { useInfiniteQuery, useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon } from 'lucide-react';
import {
  Combobox,
  ComboboxInput,
  ComboboxContent,
  ComboboxList,
  ComboboxItem,
  ComboboxEmpty,
} from '@umbrine/ui/components/combobox';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import type { components } from '@umbrine/api-client/schema';
import { api } from '../../features/criteria/api';
import { useRevisionLabel } from '../revisions/useRevisionLabel';
type CriterionReference = components['schemas']['OpeningTypeCriterionReference'];

type Summary = components['schemas']['CriterionSummary'];

export function CriterionRevisionPicker({
  organizationSlug,
  selected,
  onAdd,
  disabled,
}: {
  organizationSlug: string;
  selected: CriterionReference[];
  onAdd: (reference: CriterionReference) => void;
  disabled: boolean;
}) {
  const { t } = useTranslation('hiring');
  const revisionLabel = useRevisionLabel();
  const account = useAccount();
  const id = useId();
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 300);
  const [value, setValue] = useState<Summary | null>(null);
  const [number, setNumber] = useState('');
  const query = useInfiniteQuery({
    queryKey: ['criterion-picker', account.user.id, organizationSlug, 'pages', search],
    enabled: !disabled,
    initialPageParam: 0,
    queryFn: ({ pageParam }) =>
      api.list(organizationSlug, {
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
  const loaded = query.data?.pages.flatMap((page) => page.items) ?? [];
  const available = loaded.filter((item) => !selected.some((s) => s.criterionSlug === item.slug));
  const { fetchNextPage, hasNextPage, isFetching, isError } = query;
  // Skip pages containing only selected entries instead of displaying a false empty result.
  useEffect(() => {
    if (!disabled && available.length === 0 && hasNextPage && !isFetching && !isError)
      void fetchNextPage();
  }, [disabled, available.length, hasNextPage, isFetching, isError, fetchNextPage]);
  const detail = useQuery({
    queryKey: ['criterion', account.user.id, organizationSlug, value?.slug],
    queryFn: () => api.get(organizationSlug, value!.slug),
    enabled: !!value,
    meta: { errorDisplay: 'inline' },
  });
  const revisions = [detail.data?.draft, ...(detail.data?.publishedRevisions ?? [])].filter(
    (x) => x !== null && x !== undefined,
  );
  const options = revisions.map((x) => ({
    value: String(x.number),
    label: revisionLabel(
      x.number,
      x.number === detail.data?.draft?.number,
      x.number === detail.data?.draft?.number
        ? detail.data?.draftUpdatedAt
        : detail.data?.publishedRevisions.find((revision) => revision.number === x.number)
            ?.publishedAt,
    ),
  }));
  const selectedNumber = number || defaultRevisionNumber(detail.data);
  return (
    <div className="grid min-w-0 gap-4 rounded-lg border border-border p-4">
      <div className="grid gap-2">
        <label htmlFor={id}>{t(($) => $['types.pick'])}</label>
        <p className="m-0 text-xs text-muted-foreground">{t(($) => $['types.pickHelp'])}</p>
        <Combobox
          items={available}
          value={value}
          inputValue={input}
          disabled={disabled}
          filter={null}
          itemToStringLabel={(item) => item.name || t(($) => $['untitled'])}
          itemToStringValue={(item) => item.slug}
          isItemEqualToValue={(a, b) => a.slug === b.slug}
          onInputValueChange={(text, details) => {
            if (details.reason === 'input-change') {
              setInput(text);
              setValue(null);
              setNumber('');
            }
          }}
          onValueChange={(item) => {
            setValue(item);
            setInput(item?.name ?? '');
            setNumber('');
          }}
          autoHighlight
        >
          <ComboboxInput id={id} disabled={disabled} />
          <ComboboxContent>
            <ComboboxEmpty>
              {query.isFetching || (query.hasNextPage && !query.isError)
                ? t(($) => $['openingCriteria'])
                : loaded.length > 0
                  ? t(($) => $['types.allIncluded'])
                  : t(($) => $['noCriteria'])}
            </ComboboxEmpty>
            <ComboboxList>
              {(item: Summary) => (
                <ComboboxItem key={item.slug} value={item}>
                  {item.name || t(($) => $['untitled'])}
                </ComboboxItem>
              )}
            </ComboboxList>
            {query.hasNextPage && (
              <Button
                variant="ghost"
                size="sm"
                className="m-1"
                disabled={query.isFetching}
                onClick={() => void query.fetchNextPage()}
              >
                {t(($) => $['types.loadMore'])}
              </Button>
            )}
          </ComboboxContent>
        </Combobox>
        <Link
          to="/organizations/$organizationSlug/criteria"
          params={{ organizationSlug }}
          className="text-sm underline underline-offset-4"
        >
          {t(($) => $['types.openLibrary'])}
        </Link>
      </div>
      {value && (
        <div className="flex flex-col items-stretch gap-3 sm:flex-row sm:items-end">
          <FieldSelect
            label={t(($) => $['types.selectRevision'])}
            value={selectedNumber}
            options={options}
            onChange={setNumber}
            disabled={disabled || detail.isPending}
            className="min-w-0 sm:flex-1"
          />
          <Button
            variant="outline"
            disabled={disabled || !selectedNumber || detail.isError || detail.isPending}
            onClick={() => {
              onAdd({ criterionSlug: value.slug, revision: Number(selectedNumber) });
              setValue(null);
              setInput('');
              setNumber('');
            }}
          >
            <PlusIcon aria-hidden="true" />
            {t(($) => $['types.add'])}
          </Button>
        </div>
      )}
      <ErrorMessage error={query.error ?? detail.error} />
    </div>
  );
}

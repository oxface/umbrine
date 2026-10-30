import { useId, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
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
import { api } from '../../criteria/api';
import type { CriterionReference } from '../api';

type Summary = components['schemas']['CriterionSummary'];

export function CriterionScopePicker({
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
  const account = useAccount();
  const id = useId();
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 300);
  const [value, setValue] = useState<Summary | null>(null);
  const [number, setNumber] = useState('');
  const query = useQuery({
    queryKey: ['criterion-picker', account.user.id, organizationSlug, search],
    queryFn: () =>
      api.criteria(organizationSlug, {
        pageIndex: 0,
        pageSize: 25,
        search,
        state: '',
        sort: 'name',
        descending: false,
      }),
    meta: { errorDisplay: 'inline' },
  });
  const detail = useQuery({
    queryKey: ['criterion', account.user.id, organizationSlug, value?.slug],
    queryFn: () => api.criterion(organizationSlug, value!.slug),
    enabled: !!value,
    meta: { errorDisplay: 'inline' },
  });
  const revisions = [detail.data?.draft, ...(detail.data?.publishedRevisions ?? [])].filter(
    (x) => x !== null && x !== undefined,
  );
  const options = revisions.map((x) => ({
    value: String(x.number),
    label: `${t(($) => $['revision'], { number: x.number })}${x.number === detail.data?.draft?.number ? ` · ${t(($) => $['draft'])}` : ''}`,
  }));
  return (
    <div className="grid min-w-0 gap-4 rounded-lg border border-border p-4">
      <div className="grid gap-2">
        <label htmlFor={id}>{t(($) => $['types.pick'])}</label>
        <p className="m-0 text-xs text-muted-foreground">{t(($) => $['types.pickHelp'])}</p>
        <Combobox
          items={(query.data?.items ?? []).filter(
            (x) => !selected.some((s) => s.criterionSlug === x.slug),
          )}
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
              {query.isFetching ? t(($) => $['openingCriteria']) : t(($) => $['noCriteria'])}
            </ComboboxEmpty>
            <ComboboxList>
              {(item: Summary) => (
                <ComboboxItem key={item.slug} value={item}>
                  {item.name || t(($) => $['untitled'])}
                </ComboboxItem>
              )}
            </ComboboxList>
          </ComboboxContent>
        </Combobox>
        {Number(query.data?.totalCount ?? 0) > 25 && (
          <p className="m-0 text-xs text-muted-foreground">{t(($) => $['types.moreResults'])}</p>
        )}
      </div>
      {value && (
        <div className="flex flex-col items-stretch gap-3 sm:flex-row sm:items-end">
          <FieldSelect
            label={t(($) => $['types.selectRevision'])}
            value={number}
            options={options}
            onChange={setNumber}
            disabled={disabled || detail.isPending}
            className="min-w-0 sm:flex-1"
          />
          <Button
            variant="outline"
            disabled={disabled || !number || detail.isError || detail.isPending}
            onClick={() => {
              onAdd({ criterionSlug: value.slug, revision: Number(number) });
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

import { useDeferredValue, useState } from 'react';
import { useInfiniteQuery } from '@tanstack/react-query';
import { Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { capabilityApi, type Capability, type CapabilityKind } from './api';

export function AssessorCapabilityPicker({
  organizationSlug,
  userId,
  kind,
  selected,
  disabled,
  onChange,
}: {
  organizationSlug: string;
  userId: string;
  kind: CapabilityKind;
  selected: Capability[];
  disabled: boolean;
  onChange: (selection: Capability[]) => void;
}) {
  const { t } = useTranslation('growth');
  const [search, setSearch] = useState('');
  const needle = useDeferredValue(search);
  const query = useInfiniteQuery({
    queryKey: ['growth-assessor-capability-options', userId, organizationSlug, kind, needle],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => capabilityApi.options(organizationSlug, kind, needle, pageParam),
    getNextPageParam: (page) => {
      const next = Number(page.pageIndex) + 1;
      return next * Number(page.pageSize) < Number(page.totalCount) ? next : undefined;
    },
    meta: { errorDisplay: 'inline' },
  });
  const choices = (query.data?.pages.flatMap((page) => page.items) ?? []).filter(
    (item) => !selected.some(({ id }) => id === item.id),
  );
  const label = (item: Capability) => (item.group ? `${item.name} · ${item.group}` : item.name);
  const heading = t(($) => (kind === 'Skill' ? $.capabilitySkills : $.capabilityTags));

  return (
    <section aria-label={heading} className="grid min-w-0 gap-3">
      <h2 className="m-0 text-base font-semibold">{heading}</h2>
      <FieldSelect
        label={t(($) => (kind === 'Skill' ? $.addCapabilitySkill : $.addCapabilityTag))}
        value=""
        options={choices.map((item) => ({ value: item.id, label: label(item) }))}
        onChange={(value) => {
          const choice = choices.find((item) => item.id === value);
          if (choice) onChange([...selected, choice]);
        }}
        onSearch={setSearch}
        loading={query.isFetching}
        hasMore={query.hasNextPage}
        onLoadMore={() => void query.fetchNextPage()}
        error={query.error}
        onRetry={() => void query.refetch()}
        disabled={disabled || selected.length >= 50}
      />
      {selected.length > 0 && (
        <ul className="m-0 grid list-none gap-2 p-0">
          {selected.map((item) => (
            <li
              key={item.id}
              className="flex min-w-0 items-center justify-between gap-2 rounded-md border border-border px-3 py-1.5"
            >
              <span className="min-w-0 wrap-break-word text-sm">{label(item)}</span>
              <Button
                variant="ghost"
                size="icon"
                type="button"
                aria-label={t(($) => $.removeCapability, { name: label(item) })}
                disabled={disabled}
                onClick={() => onChange(selected.filter(({ id }) => id !== item.id))}
              >
                <Trash2Icon aria-hidden="true" />
              </Button>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

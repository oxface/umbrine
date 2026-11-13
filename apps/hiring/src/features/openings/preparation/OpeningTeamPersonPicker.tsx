import { RotateCcwIcon } from 'lucide-react';
import { useState } from 'react';
import { useInfiniteQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Button } from '@umbrine/ui/components/button';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { PagedPersonPicker } from '@/shared/people/PagedPersonPicker';
import { preparationApi, type TeamPerson } from './api';
export function OpeningTeamPersonPicker({
  organizationSlug,
  label,
  value,
  onChange,
  disabled,
}: {
  organizationSlug: string;
  label: string;
  value: TeamPerson | null;
  onChange: (value: TeamPerson | null) => void;
  disabled: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [search, setSearch] = useState('');
  const debounced = useDebouncedValue(search, 300);
  const query = useInfiniteQuery({
    queryKey: ['opening-team-candidates', account.user.id, organizationSlug, debounced],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => preparationApi.candidates(organizationSlug, debounced, pageParam),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    enabled: !disabled,
    meta: { errorDisplay: 'inline' },
  });
  const loaded = query.data?.pages.flatMap((page) => page.items) ?? [];
  const option = (person: TeamPerson) => ({
    id: person.personId,
    label: person.displayName,
    description: t(
      ($) =>
        $[
          !person.isAvailable
            ? 'preparation.unavailable'
            : person.hasAccount
              ? 'preparation.linked'
              : 'preparation.unlinked'
        ],
    ),
  });
  return (
    <div className="grid gap-2">
      <PagedPersonPicker
        label={label}
        items={loaded.map(option)}
        value={value ? option(value) : null}
        search={search || value?.displayName || ''}
        onSearch={setSearch}
        onSelect={(item) =>
          onChange(item ? (loaded.find((person) => person.personId === item.id) ?? null) : null)
        }
        pending={query.isFetching}
        disabled={disabled}
        hasMore={!!query.hasNextPage}
        onMore={() => void query.fetchNextPage()}
      />
      {value && (
        <Button
          variant="outline"
          size="sm"
          className="justify-self-start"
          disabled={disabled}
          onClick={() => {
            onChange(null);
            setSearch('');
          }}
        >
          <RotateCcwIcon aria-hidden="true" />
          {t(($) => $['preparation.clearAssignment'])}
        </Button>
      )}
      <ErrorMessage error={query.error} />
    </div>
  );
}

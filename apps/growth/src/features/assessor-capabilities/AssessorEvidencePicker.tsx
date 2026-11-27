import { useDeferredValue, useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useInfiniteQuery } from '@tanstack/react-query';
import { Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { capabilityApi, type AssessorEvidenceChoice } from './api';
import { useAssessorEvidenceLabel } from './useAssessorEvidenceLabel';

function choiceKey({ reference }: AssessorEvidenceChoice) {
  return `${reference.kind}:${reference.sourceId}:${reference.skillSlug}`;
}

export function AssessorEvidencePicker({
  organizationSlug,
  userId,
  selected,
  disabled,
  onChange,
}: {
  organizationSlug: string;
  userId: string;
  selected: AssessorEvidenceChoice[];
  disabled: boolean;
  onChange: (choices: AssessorEvidenceChoice[]) => void;
}) {
  const { t } = useTranslation('growth');
  const evidenceLabel = useAssessorEvidenceLabel();
  const [search, setSearch] = useState('');
  const needle = useDeferredValue(search);
  const query = useInfiniteQuery({
    queryKey: ['growth-assessor-evidence-options', userId, organizationSlug, needle],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => capabilityApi.evidenceOptions(organizationSlug, needle, pageParam),
    getNextPageParam: (page) => {
      const next = Number(page.pageIndex) + 1;
      return next * Number(page.pageSize) < Number(page.totalCount) ? next : undefined;
    },
    meta: { errorDisplay: 'inline' },
  });
  const keys = new Set(selected.map(choiceKey));
  const options = (query.data?.pages.flatMap((page) => page.items) ?? []).filter(
    (choice) => !keys.has(choiceKey(choice)),
  );

  return (
    <section
      aria-label={t(($) => $.supportingAssessorEvidence)}
      className="grid min-w-0 gap-3 border-t border-border pt-4"
    >
      <h2 className="m-0 text-base font-semibold">{t(($) => $.supportingAssessorEvidence)}</h2>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $.assessorEvidenceHelp)}</p>
      <FieldSelect
        label={t(($) => $.addAssessorEvidence)}
        value=""
        options={options.map((choice) => ({
          value: choiceKey(choice),
          label: evidenceLabel(choice.summary),
        }))}
        onChange={(key) => {
          const choice = options.find((item) => choiceKey(item) === key);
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
              key={choiceKey(item)}
              className="flex min-w-0 items-center justify-between gap-2 rounded-md border border-border px-3 py-1.5"
            >
              <Link
                to="/organizations/$organizationSlug/performance-reviews/$reviewId"
                params={{ organizationSlug, reviewId: item.reviewId }}
                className="min-w-0 wrap-break-word text-sm text-primary hover:underline"
              >
                {evidenceLabel(item.summary)}
              </Link>
              <Button
                variant="ghost"
                size="icon"
                type="button"
                aria-label={t(($) => $.removeCapability, { name: evidenceLabel(item.summary) })}
                disabled={disabled}
                onClick={() =>
                  onChange(selected.filter((choice) => choiceKey(choice) !== choiceKey(item)))
                }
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

import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useInfiniteQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { PlusIcon, PencilIcon, Trash2Icon, CheckIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { roadmapApi } from '../roadmap/api';
import type { ExperienceContent } from './api';
type Skill = ExperienceContent['skills'][number];

export function ExperienceSkills({
  organizationSlug,
  userId,
  value,
  maximum,
  editable,
  onChange,
}: {
  organizationSlug: string;
  userId: string;
  value: Skill[];
  maximum: number;
  editable: boolean;
  onChange: (value: Skill[]) => void;
}) {
  const { t } = useTranslation('experience');
  const [editing, setEditing] = useState<Skill | 'new' | null>(null);
  const columns: ColumnDef<typeof collectionTableFeatures, Skill>[] = [
    { id: 'skill', header: t(($) => $.skill), accessorKey: 'skillName', enableSorting: false },
    {
      id: 'months',
      header: t(($) => $.months),
      accessorFn: (row) => String(row.activeMonths),
      enableSorting: false,
    },
    {
      id: 'actions',
      header: t(($) => $.actions),
      enableSorting: false,
      cell: ({ row }) =>
        editable && (
          <div className="flex items-center gap-2">
            <Button size="sm" variant="outline" onClick={() => setEditing(row.original)}>
              <PencilIcon aria-hidden="true" />
              {t(($) => $.editSkill)}
            </Button>
            <Button
              size="icon-sm"
              variant="outline"
              aria-label={`${t(($) => $.remove)}: ${row.original.skillName}`}
              onClick={() => onChange(value.filter((s) => s.skillSlug !== row.original.skillSlug))}
            >
              <Trash2Icon aria-hidden="true" />
            </Button>
          </div>
        ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: value,
    columns,
    getRowId: (row) => row.skillSlug,
    manualPagination: true,
    manualSorting: true,
  });
  return (
    <section className="space-y-4">
      <div className="flex items-start justify-between gap-3">
        <p className="text-sm text-muted-foreground">{t(($) => $.monthsHelp)}</p>
        {editable && (
          <Button variant="outline" onClick={() => setEditing('new')}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $.addSkill)}
          </Button>
        )}
      </div>
      <div className="overflow-hidden rounded-lg border border-border">
        <CollectionResults
          table={table}
          label={t(($) => $.skills)}
          identityColumn="skill"
          recordLabel={(row) => row.skillName}
        />
      </div>
      {editing && (
        <SkillEstimateEditor
          key={editing === 'new' ? 'new' : editing.skillSlug}
          organizationSlug={organizationSlug}
          userId={userId}
          initial={editing === 'new' ? undefined : editing}
          existing={value}
          maximum={maximum}
          onClose={() => setEditing(null)}
          onApply={(skill) => {
            onChange([...value.filter((s) => s.skillSlug !== skill.skillSlug), skill]);
            setEditing(null);
          }}
        />
      )}
    </section>
  );
}
function SkillEstimateEditor({
  organizationSlug,
  userId,
  initial,
  existing,
  maximum,
  onApply,
  onClose,
}: {
  organizationSlug: string;
  userId: string;
  initial?: Skill;
  existing: Skill[];
  maximum: number;
  onApply: (skill: Skill) => void;
  onClose: () => void;
}) {
  const { t } = useTranslation('experience');
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 200);
  const query = useInfiniteQuery({
    queryKey: ['experience-skill-options', userId, organizationSlug, search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => roadmapApi.skills(organizationSlug, search, pageParam),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    enabled: !initial,
    meta: { errorDisplay: 'inline' },
  });
  const options =
    query.data?.pages
      .flatMap((page) => page.items)
      .filter((skill) => !existing.some((s) => s.skillSlug === skill.slug)) ?? [];
  const form = useForm({
    defaultValues: {
      slug: initial?.skillSlug ?? '',
      months: initial ? String(initial.activeMonths) : '',
    },
    onSubmit: ({ value }) => {
      const choice = initial ?? options.find((s) => s.slug === value.slug);
      if (choice)
        onApply({
          skillSlug: value.slug,
          skillName: 'skillName' in choice ? choice.skillName : choice.name,
          activeMonths: Number(value.months),
        });
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const valid =
    !!values.slug &&
    Number.isFinite(Number(values.months)) &&
    Number(values.months) > 0 &&
    Number(values.months) <= maximum;
  useUnsavedChanges(
    values.slug !== (initial?.skillSlug ?? '') ||
      values.months !== (initial ? String(initial.activeMonths) : ''),
  );
  return (
    <RecordPanel title={t(($) => (initial ? $.editSkill : $.addSkill))} onClose={onClose}>
      <form
        className="space-y-5"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        {initial ? (
          <h3>{initial.skillName}</h3>
        ) : (
          <FieldSelect
            label={t(($) => $.skill)}
            value={values.slug}
            options={[
              { value: '', label: t(($) => $.chooseSkill) },
              ...options.map((skill) => ({ value: skill.slug, label: skill.name })),
            ]}
            onChange={(slug) => form.setFieldValue('slug', slug)}
            onSearch={setInput}
            loading={query.isFetching || input !== search}
            error={query.error}
            onRetry={() => void query.refetch()}
            hasMore={query.hasNextPage}
            onLoadMore={() => void query.fetchNextPage()}
          />
        )}
        <TextField
          label={t(($) => $.months)}
          description={t(($) => $.monthsHelp)}
          type="number"
          min="0.0001"
          max={String(maximum)}
          step="0.0001"
          value={values.months}
          onChange={(months) => form.setFieldValue('months', months)}
        />
        {values.months && !valid && (
          <p className="text-sm text-destructive">{t(($) => $.invalidMonths)}</p>
        )}
        <Button type="submit" disabled={!valid}>
          <CheckIcon aria-hidden="true" />
          {t(($) => $.save)}
        </Button>
      </form>
    </RecordPanel>
  );
}

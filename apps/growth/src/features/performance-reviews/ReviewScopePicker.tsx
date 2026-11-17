import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useInfiniteQuery, useQuery } from '@tanstack/react-query';
import { PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { performanceApi, type Preparation } from './api';

export function ReviewScopePicker({
  organizationSlug,
  userId,
  existing,
  onClose,
  onAdd,
}: {
  organizationSlug: string;
  userId: string;
  existing: string[];
  onClose: () => void;
  onAdd: (value: Preparation['skills'][number]) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 200);
  const form = useForm({
    defaultValues: { skillSlug: '', revision: 0, targetLevelKey: '', pointKeys: [] as string[] },
  });
  const value = useSelector(form.store, (state) => state.values);
  const skills = useInfiniteQuery({
    queryKey: ['growth-performance-skill-options', userId, organizationSlug, search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => performanceApi.skills(organizationSlug, search, pageParam),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  const options = skills.data?.pages.flatMap((page) => page.items) ?? [];
  const definition = useQuery({
    queryKey: [
      'growth-performance-skill-definition',
      userId,
      organizationSlug,
      value.skillSlug,
      value.revision,
    ],
    queryFn: () => performanceApi.skill(organizationSlug, value.skillSlug, value.revision),
    enabled: !!value.skillSlug,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <RecordPanel title={t(($) => $.addSkill)} onClose={onClose}>
      <div className="space-y-5">
        <FieldSelect
          label={t(($) => $.skill)}
          value={value.skillSlug}
          onChange={(slug) => {
            const selected = options.find((s) => s.slug === slug);
            form.setFieldValue('skillSlug', slug);
            form.setFieldValue('revision', Number(selected?.publishedRevision ?? 0));
            form.setFieldValue('targetLevelKey', '');
            form.setFieldValue('pointKeys', []);
          }}
          options={[
            { value: '', label: t(($) => $.chooseSkill) },
            ...options
              .filter((s) => !existing.includes(s.slug))
              .map((s) => ({ value: s.slug, label: s.name })),
          ]}
          onSearch={setInput}
          loading={skills.isFetching || input !== search}
          error={skills.error}
          onRetry={() => void skills.refetch()}
          hasMore={skills.hasNextPage}
          onLoadMore={() => void skills.fetchNextPage()}
        />
        {!!value.skillSlug && (
          <QueryContent state={definition} loading={t(($) => $.loading)}>
            {(rubric) => (
              <div className="space-y-5">
                <FieldSelect
                  label={t(($) => $.target)}
                  value={value.targetLevelKey}
                  options={[
                    { value: '', label: t(($) => $.target) },
                    ...rubric.content.levels.map((level) => ({
                      value: level.key,
                      label: level.label,
                    })),
                  ]}
                  onChange={(key) => form.setFieldValue('targetLevelKey', key)}
                />
                <p className="text-sm">{t(($) => $.selectedPoints)}</p>
                {rubric.content.levels.map((level) => (
                  <section className="space-y-2" key={level.key}>
                    <h3>{level.label}</h3>
                    {level.points.map((point) => (
                      <label key={point.key} className="flex items-start gap-2 text-sm">
                        <Checkbox
                          checked={value.pointKeys.includes(point.key)}
                          onCheckedChange={(checked) =>
                            form.setFieldValue(
                              'pointKeys',
                              checked
                                ? [...value.pointKeys, point.key]
                                : value.pointKeys.filter((key) => key !== point.key),
                            )
                          }
                        />
                        <span className="whitespace-pre-wrap">{point.description}</span>
                      </label>
                    ))}
                  </section>
                ))}
                <Button disabled={!value.targetLevelKey} onClick={() => onAdd(value)}>
                  <PlusIcon aria-hidden="true" />
                  {t(($) => $.addSkill)}
                </Button>
              </div>
            )}
          </QueryContent>
        )}
      </div>
    </RecordPanel>
  );
}

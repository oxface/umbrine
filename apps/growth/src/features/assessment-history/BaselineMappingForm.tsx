import { useDeferredValue, useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useInfiniteQuery, useMutation } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { baselineApi, type BaselineReview, type BaselineRubric } from './baseline-api';

export function BaselineMappingForm({
  organizationSlug,
  review,
  onBusy,
  onConfirmed,
}: {
  organizationSlug: string;
  review: BaselineReview;
  onBusy: (pending: boolean) => void;
  onConfirmed: (review: BaselineReview) => Promise<void>;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('assessmentHistory');
  const [search, setSearch] = useState('');
  const deferred = useDeferredValue(search);
  const rubrics = useInfiniteQuery({
    queryKey: ['historical-baseline-rubrics', user.id, organizationSlug, review.id, deferred],
    initialPageParam: 0,
    queryFn: ({ pageParam }) =>
      baselineApi.rubrics(organizationSlug, review.id, deferred, pageParam),
    getNextPageParam: (last) =>
      (Number(last.pageIndex) + 1) * Number(last.pageSize) < Number(last.totalCount)
        ? Number(last.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  const confirm = useMutation({
    mutationFn: (mapping: { rubric: BaselineRubric; levelKey: string }) =>
      baselineApi.confirm(organizationSlug, review.id, {
        skillSlug: mapping.rubric.skillSlug,
        revision: mapping.rubric.revision,
        levelKey: mapping.levelKey,
        expectedVersion: review.version,
      }),
    onMutate: () => onBusy(true),
    onSuccess: onConfirmed,
    onSettled: () => onBusy(false),
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { rubric: null as BaselineRubric | null, levelKey: '' },
    onSubmit: async ({ value }) => {
      if (!value.rubric || !value.levelKey) return;

      await confirm
        .mutateAsync({ rubric: value.rubric, levelKey: value.levelKey })
        .catch(() => undefined);
    },
  });
  const { rubric, levelKey } = useSelector(form.store, (state) => state.values);
  const options = rubrics.data?.pages.flatMap((page) => page.items) ?? [];
  const choices =
    rubric && !options.some((item) => item.skillSlug === rubric.skillSlug)
      ? [...options, rubric]
      : options;
  const selectedLevel = rubric?.levels.find((level) => level.key === levelKey);
  useUnsavedChanges(!!rubric && !confirm.isSuccess);

  return (
    <form
      className="grid gap-4 border-t border-border pt-4"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <h2 className="m-0 text-base font-semibold">{t(($) => $.baselineMapping)}</h2>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $.baselineMappingHelp)}</p>
      <div className="grid gap-4 sm:grid-cols-2">
        <FieldSelect
          label={t(($) => $.baselinePublishedSkill)}
          value={rubric?.skillSlug ?? ''}
          labelSize="sm"
          options={[
            { value: '', label: t(($) => $.baselineChooseSkill) },
            ...choices.map((item) => ({
              value: item.skillSlug,
              label: t(($) => $.baselineSkillRevision, {
                name: item.skillName,
                revision: item.revision,
              }),
            })),
          ]}
          onSearch={setSearch}
          onChange={(skillSlug) => {
            form.setFieldValue(
              'rubric',
              choices.find((item) => item.skillSlug === skillSlug) ?? null,
            );
            form.setFieldValue('levelKey', '');
          }}
          hasMore={rubrics.hasNextPage}
          loading={rubrics.isFetching}
          onLoadMore={() => void rubrics.fetchNextPage()}
          error={rubrics.error}
          onRetry={() => void rubrics.refetch()}
          disabled={confirm.isPending}
        />
        <FieldSelect
          label={t(($) => $.baselinePublishedLevel)}
          value={levelKey}
          labelSize="sm"
          options={[
            { value: '', label: t(($) => $.baselineChooseLevel) },
            ...(rubric?.levels ?? []).map(({ key, label }) => ({ value: key, label })),
          ]}
          onChange={(key) => form.setFieldValue('levelKey', key)}
          disabled={!rubric || confirm.isPending}
        />
      </div>
      {selectedLevel?.description && (
        <p className="m-0 whitespace-pre-wrap text-sm text-muted-foreground">
          {selectedLevel.description}
        </p>
      )}
      <ErrorMessage error={confirm.error} />
      <Button
        type="submit"
        className="justify-self-start"
        disabled={!rubric || !levelKey || confirm.isPending}
      >
        {t(($) => $.confirmBaseline)}
      </Button>
    </form>
  );
}

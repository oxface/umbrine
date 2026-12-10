import { PlusIcon } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { useInfiniteQuery, useQuery } from '@tanstack/react-query';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useTranslation } from '@umbrine/i18n';
import { useAccount } from '@umbrine/auth';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { api, type ProfileContent, type ProfileRequirementDetail } from './api';
export function ProfileRequirementPicker({
  organizationSlug,
  requirements,
  onAdd,
  initial,
  disabled = false,
}: {
  organizationSlug: string;
  requirements: ProfileContent['requirements'];
  initial?: ProfileContent['requirements'][number];
  disabled?: boolean;
  onAdd: (requirement: ProfileRequirementDetail) => void;
}) {
  const { t } = useTranslation('growth');
  const account = useAccount();
  const [input, setSearch] = useState('');
  const search = useDebouncedValue(input, 200);
  const [skillSlug, setSkillSlug] = useState(initial?.skillSlug ?? '');
  const [number, setNumber] = useState<number | undefined>(
    initial ? Number(initial.revision) : undefined,
  );
  const [levelKey, setLevelKey] = useState(initial?.levelKey ?? '');
  const list = useInfiniteQuery({
    queryKey: ['growth-skill-options', account.user.id, organizationSlug, 'pages', search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) =>
      api.skills(organizationSlug, {
        pageIndex: pageParam,
        pageSize: 25,
        search,
        state: 'published',
      }),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  const skill = useQuery({
    queryKey: ['growth-skill', account.user.id, organizationSlug, skillSlug],
    queryFn: () => api.skill(organizationSlug, skillSlug),
    enabled: !!skillSlug,
    meta: { errorDisplay: 'inline' },
  });
  const revisionNumber =
    number ?? (skill.data?.published ? Number(skill.data.published.number) : undefined);
  // Pin the first observed publication; a background refresh must not advance this choice.
  if (number === undefined && skill.data?.published) setNumber(Number(skill.data.published.number));
  const revision = useQuery({
    queryKey: [
      'growth-skill-revision',
      account.user.id,
      organizationSlug,
      skillSlug,
      revisionNumber,
    ],
    queryFn: () => api.skillRevision(organizationSlug, skillSlug, revisionNumber!),
    enabled: !!skillSlug && revisionNumber !== undefined,
    meta: { errorDisplay: 'inline' },
  });
  const loaded = list.data?.pages.flatMap((page) => page.items) ?? [];
  const options = (input === search ? loaded : [])
    .filter((item) => !requirements.some((requirement) => requirement.skillSlug === item.slug))
    .map((item) => ({ value: item.slug, label: item.name || t(($) => $.untitled) }));
  const { fetchNextPage, hasNextPage, isFetching, isError } = list;
  useEffect(() => {
    if (!options.length && hasNextPage && !isFetching && !isError && input === search)
      void fetchNextPage();
  }, [options.length, hasNextPage, isFetching, isError, fetchNextPage, input, search]);
  useUnsavedChanges(
    skillSlug !== (initial?.skillSlug ?? '') ||
      levelKey !== (initial?.levelKey ?? '') ||
      (initial ? revisionNumber !== Number(initial.revision) : !!skillSlug),
  );
  if (skill.data && !search && !options.some((item) => item.value === skillSlug))
    options.push({
      value: skillSlug,
      label: skill.data.published?.content.name ?? t(($) => $.untitled),
    });
  return (
    <fieldset disabled={disabled} className="grid gap-4 rounded-xl border border-border p-4">
      <legend className="px-2 text-sm font-medium">{t(($) => $.addSkillAction)}</legend>
      <ErrorMessage error={list.error ?? skill.error ?? revision.error} />
      <FieldSelect
        disabled={disabled}
        label={t(($) => $.selectSkill)}
        onSearch={setSearch}
        loading={list.isFetching || input !== search}
        hasMore={list.hasNextPage}
        onLoadMore={() => void list.fetchNextPage()}
        error={list.error}
        onRetry={() => void list.refetch()}
        emptyText={
          loaded.length
            ? t(($) => $.allRequirementsIncluded)
            : search
              ? undefined
              : t(($) => $.noPublishedSkills)
        }
        value={skillSlug}
        options={[{ value: '', label: t(($) => $.selectSkill) }, ...options]}
        onChange={(value) => {
          setSkillSlug(value);
          setNumber(undefined);
          setLevelKey('');
        }}
      />
      {skill.data && (
        <FieldSelect
          disabled={disabled}
          label={t(($) => $.selectRevision)}
          value={String(revisionNumber ?? '')}
          options={skill.data.publishedRevisions.map((n) => ({
            value: String(n),
            label: t(($) => $.revision, { number: n }),
          }))}
          onChange={(value) => {
            setNumber(Number(value));
            setLevelKey('');
          }}
        />
      )}
      {revision.data && (
        <FieldSelect
          disabled={disabled}
          label={t(($) => $.selectLevel)}
          value={levelKey}
          options={[
            { value: '', label: t(($) => $.selectLevel) },
            ...revision.data.content.levels.map((level) => ({
              value: level.key,
              label: level.label,
            })),
          ]}
          onChange={setLevelKey}
        />
      )}
      {revision.data && levelKey && (
        <p className="whitespace-pre-wrap text-sm">
          {revision.data.content.levels.find((level) => level.key === levelKey)?.description}
        </p>
      )}
      <Button
        className="justify-self-start"
        variant="outline"
        disabled={
          disabled ||
          !revision.data?.isPublished ||
          !levelKey ||
          requirements.some((requirement) => requirement.skillSlug === skillSlug)
        }
        onClick={() => {
          const level = revision.data?.content.levels.find((item) => item.key === levelKey);
          if (!revision.data || !level) return;
          onAdd({
            skillSlug,
            revision: revision.data.number,
            levelKey,
            skillName: revision.data.content.name,
            levelLabel: level.label,
          });
          setSkillSlug('');
          setNumber(undefined);
          setLevelKey('');
        }}
      >
        <PlusIcon aria-hidden="true" />
        {t(($) => $[initial ? 'updateRequirement' : 'addSkillAction'])}
      </Button>
    </fieldset>
  );
}
/** Formats one pinned requirement from its server-resolved skill name and level label. */
export function RequirementLabel({ requirement }: { requirement: ProfileRequirementDetail }) {
  const { t } = useTranslation('growth');
  return (
    <div>
      {t(($) => $.requirementReference, {
        skill: requirement.skillName,
        revision: requirement.revision,
        level: requirement.levelLabel,
      })}
    </div>
  );
}

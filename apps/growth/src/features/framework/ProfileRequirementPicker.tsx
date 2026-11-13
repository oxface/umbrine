import { useState } from 'react';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { useAccount } from '@umbrine/auth';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { api, type ProfileContent } from './api';
export function ProfileRequirementPicker({
  organizationSlug,
  requirements,
  onAdd,
}: {
  organizationSlug: string;
  requirements: ProfileContent['requirements'];
  onAdd: (requirement: ProfileContent['requirements'][number]) => void;
}) {
  const { t } = useTranslation('growth');
  const account = useAccount();
  const [input, setSearch] = useState('');
  const search = useDebouncedValue(input, 200);
  const [skillSlug, setSkillSlug] = useState('');
  const [number, setNumber] = useState<number>();
  const [levelKey, setLevelKey] = useState('');
  const list = useQuery({
    queryKey: ['growth-skill-options', account.user.id, organizationSlug, search],
    queryFn: () =>
      api.skills(organizationSlug, { pageIndex: 0, pageSize: 25, search, state: 'published' }),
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
  const options = (list.data?.items ?? [])
    .filter((item) => !requirements.some((requirement) => requirement.skillSlug === item.slug))
    .map((item) => ({ value: item.slug, label: item.name || t(($) => $.untitled) }));
  if (skill.data && !search && !options.some((item) => item.value === skillSlug))
    options.push({
      value: skillSlug,
      label: skill.data.published?.content.name ?? t(($) => $.untitled),
    });
  return (
    <fieldset className="grid gap-4 rounded-xl border border-border p-4">
      <legend className="px-2 text-sm font-medium">{t(($) => $.addRequirement)}</legend>
      <ErrorMessage error={list.error ?? skill.error ?? revision.error} />
      <FieldSelect
        label={t(($) => $.selectSkill)}
        onSearch={setSearch}
        loading={list.isFetching}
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
          !revision.data?.isPublished ||
          !levelKey ||
          requirements.some((requirement) => requirement.skillSlug === skillSlug)
        }
        onClick={() => {
          if (!revision.data || !levelKey) return;
          onAdd({ skillSlug, revision: revision.data.number, levelKey });
          setSkillSlug('');
          setNumber(undefined);
          setLevelKey('');
        }}
      >
        {t(($) => $.addRequirement)}
      </Button>
    </fieldset>
  );
}
export function RequirementLabel({
  organizationSlug,
  requirement,
}: {
  organizationSlug: string;
  requirement: ProfileContent['requirements'][number];
}) {
  const { t } = useTranslation('growth');
  const account = useAccount();
  const query = useQuery({
    queryKey: [
      'growth-skill-revision',
      account.user.id,
      organizationSlug,
      requirement.skillSlug,
      requirement.revision,
    ],
    queryFn: () =>
      api.skillRevision(organizationSlug, requirement.skillSlug, Number(requirement.revision)),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div>
      <ErrorMessage error={query.error} />
      {query.isPending
        ? t(($) => $.loading)
        : query.data &&
          t(($) => $.requirementReference, {
            skill: query.data.content.name,
            revision: requirement.revision,
            level:
              query.data.content.levels.find((level) => level.key === requirement.levelKey)
                ?.label ?? '',
          })}
    </div>
  );
}

import { ExperienceGap } from '../experience/ExperienceGap';
import { LinkIcon } from 'lucide-react';
import { useRoadmapOptions } from './useRoadmapOptions';
import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { GapIndicator } from './GapIndicator';
import { planningGap } from './planning-gap';
import { roadmapApi, type Baseline, type Requirement } from './api';
import { sharedRoadmapsApi } from '../mentoring/api';
import { reviewApi } from '../objective-reviews/api';
import { requirementLevels } from '../framework/skill-requirements';

export function SkillMapping({
  organizationSlug,
  onSelect,
  actionLabel,
  points = false,
  existing = [],
  baselines,
}: {
  organizationSlug: string;
  onSelect: (requirement: Requirement) => void;
  actionLabel: string;
  points?: boolean;
  existing?: Requirement[];
  baselines?: Baseline[];
}) {
  const { t } = useTranslation('roadmap');
  const account = useAccount();
  const [slug, setSlug] = useState('');
  const [revision, setRevision] = useState('1');
  const [levelKey, setLevelKey] = useState('');
  const [pointKey, setPointKey] = useState('');
  const picker = useRoadmapOptions(organizationSlug, 'skills');
  const options = picker.query;
  const number = Number(revision);
  const revisions = useQuery({
    queryKey: ['roadmap-skill-revisions', account.user.id, organizationSlug, slug],
    queryFn: () => roadmapApi.skillRevisions(organizationSlug, slug),
    enabled: !!slug,
    meta: { errorDisplay: 'inline' },
  });
  const source = useQuery({
    queryKey: ['roadmap-skill-source', account.user.id, organizationSlug, slug, number],
    queryFn: () => roadmapApi.skill(organizationSlug, slug, number),
    enabled: !!slug && Number.isSafeInteger(number) && number > 0,
    meta: { errorDisplay: 'inline' },
  });
  const level = source.data?.content.levels.find((item) => item.key === levelKey);
  const chosen: Requirement = {
    skillSlug: slug,
    revision: number,
    levelKey,
    pointKey: points && pointKey ? pointKey : null,
  };
  const duplicate = existing.some(
    (item) =>
      item.skillSlug === slug &&
      Number(item.revision) === number &&
      item.levelKey === levelKey &&
      item.pointKey === chosen.pointKey,
  );
  return (
    <fieldset className="grid min-w-0 gap-4 rounded-xl border border-border p-4">
      <legend className="px-2 text-sm font-medium">{actionLabel}</legend>
      <ErrorMessage error={options.error ?? revisions.error ?? source.error} />
      <FieldSelect
        label={t(($) => $.selectSkill)}
        {...picker.field}
        value={slug}
        options={[
          { value: '', label: t(($) => $.selectSkill) },
          ...picker.items.map((item) => ({ value: item.slug, label: item.name })),
        ]}
        onChange={(value) => {
          setSlug(value);
          setRevision(String(picker.items.find((item) => item.slug === value)?.revision ?? 1));
          setLevelKey('');
          setPointKey('');
        }}
      />
      {options.data && !picker.input && !picker.items.length && !options.isFetching && (
        <p className="text-sm">{t(($) => $.noDefinitions)}</p>
      )}
      {!!slug && (
        <FieldSelect
          label={t(($) => $.revision)}
          value={revision}
          loading={revisions.isFetching}
          disabled={revisions.isPending || revisions.isError}
          options={(revisions.data ?? [number]).map((value) => ({
            value: String(value),
            label: String(value),
          }))}
          onChange={(value) => {
            setRevision(value);
            setLevelKey('');
            setPointKey('');
          }}
        />
      )}
      {source.data && (
        <FieldSelect
          label={t(($) => $.selectLevel)}
          value={levelKey}
          options={[
            { value: '', label: t(($) => $.selectLevel) },
            ...source.data.content.levels.map((item) => ({ value: item.key, label: item.label })),
          ]}
          onChange={(value) => {
            setLevelKey(value);
            setPointKey('');
          }}
        />
      )}
      {level && <p className="whitespace-pre-wrap wrap-break-word text-sm">{level.description}</p>}
      {level && source.data && baselines && (
        <GapIndicator
          gap={planningGap(
            chosen,
            baselines.find((item) => item.skillSlug === slug),
            source.data.content.levels,
          )}
        />
      )}
      {points && level && (
        <FieldSelect
          label={t(($) => $.selectPoint)}
          value={pointKey}
          options={[
            { value: '', label: t(($) => $.wholeLevel) },
            ...level.points.map((item) => ({ value: item.key, label: item.description })),
          ]}
          onChange={setPointKey}
        />
      )}
      <Button
        type="button"
        variant="outline"
        className="justify-self-start"
        disabled={!level || duplicate || source.isPending || source.isError}
        onClick={() => {
          onSelect(chosen);
          setSlug('');
          setLevelKey('');
          setPointKey('');
        }}
      >
        <LinkIcon aria-hidden="true" />
        {actionLabel}
      </Button>
    </fieldset>
  );
}

export function SkillReference({
  sharedPersonSlug,
  assignedObjectiveSlug,
  organizationSlug,
  requirement,
  compact = false,
  defaultOpen = false,
}: {
  sharedPersonSlug?: string;
  assignedObjectiveSlug?: string;
  organizationSlug: string;
  requirement: Requirement;
  compact?: boolean;
  defaultOpen?: boolean;
}) {
  const { t } = useTranslation('roadmap');
  const account = useAccount();
  const [open, setOpen] = useState(defaultOpen);
  const query = useQuery({
    queryKey: [
      ...(assignedObjectiveSlug
        ? ['growth-review', account.user.id, organizationSlug, assignedObjectiveSlug, 'skill']
        : sharedPersonSlug
          ? ['growth-shared', account.user.id, organizationSlug, sharedPersonSlug, 'skill']
          : ['roadmap-skill-source', account.user.id, organizationSlug]),
      requirement.skillSlug,
      Number(requirement.revision),
    ],
    queryFn: () =>
      assignedObjectiveSlug
        ? reviewApi.skill(
            organizationSlug,
            assignedObjectiveSlug,
            requirement.skillSlug,
            requirement.revision,
          )
        : sharedPersonSlug
          ? sharedRoadmapsApi.skill(
              organizationSlug,
              sharedPersonSlug,
              requirement.skillSlug,
              requirement.revision,
            )
          : roadmapApi.skill(organizationSlug, requirement.skillSlug, requirement.revision),
    meta: { errorDisplay: 'inline' },
  });
  const source = query.error ? undefined : query.data?.content;
  const level = source?.levels.find((item) => item.key === requirement.levelKey);
  const point = level?.points.find((item) => item.key === requirement.pointKey);
  const lower = source
    ? requirementLevels(source.levels, requirement.levelKey, requirement.pointKey).filter(
        (item) => item.key !== requirement.levelKey,
      )
    : [];
  const label = query.isPending
    ? t(($) => $.loading)
    : source &&
      level &&
      (point
        ? t(($) => $.pointReference, {
            skill: source.name,
            revision: requirement.revision,
            level: level.label,
            point: point.description,
          })
        : t(($) => $.reference, {
            skill: source.name,
            revision: requirement.revision,
            level: level.label,
          }));
  if (compact)
    return (
      <>
        <ErrorMessage error={query.error} />
        <span className="wrap-break-word font-medium">{label}</span>
      </>
    );
  return (
    <details
      open={open}
      onToggle={(event) => setOpen(event.currentTarget.open)}
      className="min-w-0 rounded-lg border border-border p-3"
    >
      <summary className="cursor-pointer wrap-break-word text-sm font-medium">{label}</summary>
      <ErrorMessage error={query.error} />
      {open && level && (
        <div className="mt-3 space-y-3 whitespace-pre-wrap wrap-break-word text-sm">
          {source && (
            <ExperienceGap
              organizationSlug={organizationSlug}
              personSlug={sharedPersonSlug}
              skillSlug={requirement.skillSlug}
              levelKey={requirement.levelKey}
              pointKey={requirement.pointKey}
              rubric={source}
            />
          )}
          {point ? (
            <div className="space-y-2">
              <p>{point.description}</p>
              {point.requiredXp !== null && (
                <p>{t(($) => $.experience, { value: String(point.requiredXp) })}</p>
              )}
            </div>
          ) : (
            <>
              {[...lower, level].map((item) => (
                <div key={item.key} className="space-y-2">
                  <h4 className="text-sm font-medium">{item.label}</h4>
                  <p>{item.description}</p>
                  {item.points.map((p) => (
                    <div key={p.key} className="space-y-2">
                      <p>{p.description}</p>
                      {p.requiredXp !== null && (
                        <p>{t(($) => $.experience, { value: String(p.requiredXp) })}</p>
                      )}
                    </div>
                  ))}
                </div>
              ))}
              {level.lowerLevelExceptions && <p>{level.lowerLevelExceptions}</p>}
            </>
          )}
        </div>
      )}
    </details>
  );
}

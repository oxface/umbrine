import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { ArrowUpIcon, PlusIcon, XIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { probationApi, type Plan, type Stage } from './api';
import { useProbationQueries } from './useProbationQueries';

const scopes = ['FullRoleProfile', 'ManualFull', 'ManualPartial'] as const;
const stageRoles = ['Employee', 'Mentor'] as const;

export function ProbationPlanFields({
  organizationSlug,
  plan,
  duration,
  reviewLocked,
  onChange,
}: {
  organizationSlug: string;
  plan: Plan;
  duration: number;
  reviewLocked?: boolean;
  onChange: (plan: Plan) => void;
}) {
  const { t } = useTranslation('personnel');
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 200);
  const { root } = useProbationQueries(organizationSlug);
  const profiles = useQuery({
    queryKey: [...root, 'profiles', search],
    queryFn: () => probationApi.profiles(organizationSlug, search),
    enabled: !reviewLocked && plan.review.scope === 'FullRoleProfile',
    meta: { errorDisplay: 'inline' },
  });
  const patchReview = (patch: Partial<Plan['review']>) =>
    onChange({ ...plan, review: { ...plan.review, ...patch } });
  const patchStage = (index: number, patch: Partial<Stage>) =>
    patchReview({
      stages: plan.review.stages.map((item, position) =>
        position === index ? { ...item, ...patch } : item,
      ),
    });
  const selectedProfile = plan.review.profileSlug
    ? `${plan.review.profileSlug}@${plan.review.profileRevision}`
    : '';
  const profileChoices = (profiles.data ?? []).map((profile) => ({
    value: `${profile.slug}@${profile.revision}`,
    label: `${profile.name} · v${profile.revision}`,
  }));
  if (selectedProfile && !profileChoices.some(({ value }) => value === selectedProfile)) {
    profileChoices.unshift({ value: selectedProfile, label: selectedProfile });
  }

  return (
    <>
      <TextField
        label={t(($) => $['probation.expectations'])}
        rows={4}
        maxLength={8000}
        value={plan.expectations}
        onChange={(expectations) => onChange({ ...plan, expectations })}
      />
      <fieldset className="space-y-3">
        <legend className="mb-2 text-sm font-medium">{t(($) => $['probation.checkIns'])}</legend>
        {plan.checkIns.map((checkIn, index) => (
          <div key={index} className="grid grid-cols-[minmax(0,1fr)_7rem_auto] items-end gap-2">
            <TextField
              label={t(($) => $['probation.checkInName'])}
              value={checkIn.name}
              maxLength={160}
              onChange={(name) =>
                onChange({
                  ...plan,
                  checkIns: plan.checkIns.map((item, position) =>
                    index === position ? { ...item, name } : item,
                  ),
                })
              }
            />
            <TextField
              label={t(($) => $['probation.checkInDay'])}
              type="number"
              min="1"
              max={String(duration)}
              value={String(checkIn.day)}
              onChange={(day) =>
                onChange({
                  ...plan,
                  checkIns: plan.checkIns.map((item, position) =>
                    index === position ? { ...item, day: Number(day) } : item,
                  ),
                })
              }
            />
            <Button
              type="button"
              size="icon"
              variant="ghost"
              title={t(($) => $['probation.removeCheckIn'], { number: index + 1 })}
              aria-label={t(($) => $['probation.removeCheckIn'], { number: index + 1 })}
              onClick={() =>
                onChange({
                  ...plan,
                  checkIns: plan.checkIns.filter((_, position) => position !== index),
                })
              }
            >
              <XIcon aria-hidden="true" />
            </Button>
          </div>
        ))}
        <Button
          type="button"
          variant="outline"
          size="lg"
          disabled={plan.checkIns.length >= 24}
          onClick={() => onChange({ ...plan, checkIns: [...plan.checkIns, { name: '', day: 1 }] })}
        >
          <PlusIcon aria-hidden="true" />
          {t(($) => $['probation.addCheckIn'])}
        </Button>
      </fieldset>
      {reviewLocked ? (
        <p className="text-sm text-muted-foreground">
          {t(($) => $['probation.reviewSetupInGrowth'])}
        </p>
      ) : (
        <fieldset className="space-y-4">
          <legend className="mb-2 text-sm font-medium">
            {t(($) => $['probation.reviewSetup'])}
          </legend>
          <div className="grid gap-3 sm:grid-cols-2">
            <TextField
              label={t(($) => $['probation.lead'])}
              type="number"
              min="0"
              max={String(Math.min(730, duration - 1))}
              value={String(plan.review.preparationLeadDays)}
              onChange={(days) => patchReview({ preparationLeadDays: Number(days) })}
            />
            <TextField
              label={t(($) => $['probation.dueOffset'])}
              description={t(($) => $['probation.dueOffsetHelp'])}
              type="number"
              min={String(Math.max(-730, 1 - duration))}
              max="730"
              value={String(plan.review.dueOffsetDays)}
              onChange={(days) => patchReview({ dueOffsetDays: Number(days) })}
            />
          </div>
          <FieldSelect
            label={t(($) => $['probation.scope'])}
            value={plan.review.scope}
            options={scopes.map((scope) => ({
              value: scope,
              label: t(($) => $[`probation.${scope}`]),
            }))}
            onChange={(scope) =>
              patchReview({
                scope: scope as Plan['review']['scope'],
                profileSlug: null,
                profileRevision: null,
              })
            }
          />
          {plan.review.scope === 'FullRoleProfile' && (
            <FieldSelect
              label={t(($) => $['probation.profile'])}
              value={selectedProfile}
              options={[
                { value: '', label: t(($) => $['probation.chooseProfile']) },
                ...profileChoices,
              ]}
              onSearch={setInput}
              loading={profiles.isFetching}
              error={profiles.error}
              onRetry={() => void profiles.refetch()}
              onChange={(key) => {
                const [profileSlug, revision] = key.split('@');
                patchReview({
                  profileSlug: profileSlug || null,
                  profileRevision: revision ? Number(revision) : null,
                });
              }}
            />
          )}
          <fieldset className="space-y-3">
            <legend className="mb-2 text-sm font-medium">{t(($) => $['probation.stages'])}</legend>
            {plan.review.stages.map((stage, index) => (
              <div key={index} className="space-y-2 rounded-lg border border-border p-3">
                <div className="grid gap-3 sm:grid-cols-2">
                  <TextField
                    label={t(($) => $['probation.stageName'])}
                    maxLength={160}
                    value={stage.name}
                    onChange={(name) => patchStage(index, { name })}
                  />
                  <FieldSelect
                    label={t(($) => $['probation.stageRole'])}
                    value={stage.role}
                    options={stageRoles.map((role) => ({
                      value: role,
                      label: t(($) => $[`probation.${role}`]),
                    }))}
                    onChange={(role) => patchStage(index, { role: role as Stage['role'] })}
                  />
                </div>
                <div className="flex justify-end gap-1">
                  <Button
                    type="button"
                    size="icon"
                    variant="ghost"
                    disabled={index === 0}
                    aria-label={t(($) => $['probation.moveStageUp'], { number: index + 1 })}
                    onClick={() => {
                      const stages = [...plan.review.stages];
                      [stages[index - 1], stages[index]] = [stages[index], stages[index - 1]];
                      patchReview({ stages });
                    }}
                  >
                    <ArrowUpIcon aria-hidden="true" />
                  </Button>
                  <Button
                    type="button"
                    size="icon"
                    variant="ghost"
                    disabled={plan.review.stages.length === 1}
                    aria-label={t(($) => $['probation.removeStage'], { number: index + 1 })}
                    onClick={() =>
                      patchReview({
                        stages: plan.review.stages.filter((_, position) => position !== index),
                      })
                    }
                  >
                    <XIcon aria-hidden="true" />
                  </Button>
                </div>
              </div>
            ))}
            <Button
              type="button"
              size="lg"
              variant="outline"
              disabled={plan.review.stages.length >= 24}
              onClick={() =>
                patchReview({ stages: [...plan.review.stages, { name: '', role: 'Mentor' }] })
              }
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $['probation.addStage'])}
            </Button>
          </fieldset>
        </fieldset>
      )}
    </>
  );
}

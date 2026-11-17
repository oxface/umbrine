import { PencilIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import type { Finding, Scope, Review } from './api';
import { ReviewExperience } from './ReviewExperience';

export function ReviewFindingEditor({
  scope,
  finding,
  onChange,
  consolidated,
  disabled,
  sources = [],
  experiencePolicy,
  experienceResult,
}: {
  sources?: Review['sources'];
  experiencePolicy?: Review['experiencePolicy'];
  experienceResult?: NonNullable<Review['experienceResults']>[number];
  scope: Scope;
  finding: Finding;
  onChange: (value: Finding) => void;
  consolidated: boolean;
  disabled: boolean;
}) {
  const { t } = useTranslation('performanceReviews');
  const { t: experienceText } = useTranslation('experience');
  const points = scope.rubric.levels
    .flatMap((level) => level.points.map((point) => ({ ...point, level: level.label })))
    .filter((point) => !scope.pointKeys.length || scope.pointKeys.includes(point.key));
  return (
    <RecordTabs
      label={scope.name}
      keepMounted
      items={[
        {
          value: 'assessment',
          label: t(($) => $.narrative),
          content: (
            <fieldset disabled={disabled} className="space-y-5 min-w-0">
              {finding.basis === 'CarriedForward' && (
                <p className="text-sm">{t(($) => $.carryHelp)}</p>
              )}
              {finding.priorSourceId &&
                sources
                  .filter((source) => source.id === finding.priorSourceId)
                  .map((source) => (
                    <p className="text-sm" key={source.id}>
                      {t(($) => $.previousResult)}: {source.author} ·{' '}
                      {formatDateTime(source.assessedAt)} ·{' '}
                      {t(($) => (source.kind === 'standing' ? $.priorStanding : $.provisional))}
                    </p>
                  ))}
              {finding.basis === 'CarriedForward' && !disabled && (
                <Button
                  variant="outline"
                  onClick={() =>
                    onChange({ ...finding, basis: 'NewAssessment', priorSourceId: null })
                  }
                >
                  <PencilIcon aria-hidden="true" />
                  {t(($) => $.assessNow)}
                </Button>
              )}
              {finding.basis !== 'CarriedForward' && (
                <FieldSelect
                  label={t(($) => $.outcome)}
                  value={finding.outcome}
                  options={(['NotAssessed', 'Demonstrated', 'NotDemonstrated'] as const).map(
                    (value) => ({ value, label: t(($) => $[value]) }),
                  )}
                  onChange={(value) =>
                    onChange({
                      ...finding,
                      outcome: value as Finding['outcome'],
                      levelKey: value === 'Demonstrated' ? finding.levelKey : null,
                      assessedPointKeys: value === 'NotAssessed' ? [] : finding.assessedPointKeys,
                      levelDecision: 'Retain',
                      basis: 'NewAssessment',
                      priorSourceId: null,
                    })
                  }
                />
              )}
              {finding.outcome === 'Demonstrated' && (
                <FieldSelect
                  label={t(($) => $.assessedLevel)}
                  value={finding.levelKey ?? ''}
                  options={[
                    { value: '', label: t(($) => $.noLevel) },
                    ...scope.rubric.levels.map((level) => ({
                      value: level.key,
                      label: level.label,
                    })),
                  ]}
                  onChange={(value) =>
                    onChange({
                      ...finding,
                      levelKey: value || null,
                      basis: 'NewAssessment',
                      priorSourceId: null,
                    })
                  }
                />
              )}
              <TextField
                label={t(($) => $.narrative)}
                value={finding.narrative}
                rows={6}
                onChange={(narrative) => onChange({ ...finding, narrative })}
              />
              {finding.outcome !== 'NotAssessed' && (
                <section className="space-y-3">
                  <h3>{t(($) => $.assessedPoints)}</h3>
                  {points.map((point) => (
                    <label key={point.key} className="flex items-start gap-3 text-sm">
                      <Checkbox
                        checked={finding.assessedPointKeys.includes(point.key)}
                        onCheckedChange={(checked) =>
                          onChange({
                            ...finding,
                            assessedPointKeys: checked
                              ? [...finding.assessedPointKeys, point.key]
                              : finding.assessedPointKeys.filter((key) => key !== point.key),
                          })
                        }
                      />
                      <span className="whitespace-pre-wrap">
                        {point.level} · {point.description}
                      </span>
                    </label>
                  ))}
                </section>
              )}
              {consolidated &&
                (finding.outcome === 'NotAssessed' || scope.pointKeys.length > 0) &&
                (finding.basis !== 'CarriedForward' ||
                  sources.some(
                    (source) =>
                      source.id === finding.priorSourceId && source.kind === 'provisional-baseline',
                  )) && (
                  <TextField
                    label={t(($) => $.deferral)}
                    value={finding.deferralReason}
                    rows={3}
                    onChange={(deferralReason) => onChange({ ...finding, deferralReason })}
                  />
                )}
              {consolidated && (
                <>
                  <FieldSelect
                    label={t(($) => $.levelDecision)}
                    value={finding.levelDecision}
                    options={(
                      [
                        'Retain',
                        ...(scope.pointKeys.length === 0 && finding.outcome === 'Demonstrated'
                          ? (['Confirm'] as const)
                          : []),
                        ...(scope.pointKeys.length === 0 && finding.outcome === 'NotDemonstrated'
                          ? (['Withdraw'] as const)
                          : []),
                      ] as const
                    ).map((value) => ({ value, label: t(($) => $[value]) }))}
                    onChange={(value) =>
                      onChange({ ...finding, levelDecision: value as Finding['levelDecision'] })
                    }
                  />
                </>
              )}
            </fieldset>
          ),
        },
        {
          value: 'experience',
          label: experienceText(($) => $.title),
          content: (
            <ReviewExperience
              scope={scope}
              finding={finding}
              sources={sources}
              policy={experiencePolicy}
              result={experienceResult}
              consolidated={consolidated}
              disabled={disabled}
              onChange={onChange}
            />
          ),
        },
        {
          value: 'requirements',
          label: t(($) => $.requirements),
          content: (
            <div className="space-y-5">
              <p className="whitespace-pre-wrap">{scope.rubric.description}</p>
              {scope.rubric.levels.map((level) => (
                <section key={level.key}>
                  <h3>{level.label}</h3>
                  <p className="whitespace-pre-wrap text-sm">{level.description}</p>
                  <ul className="space-y-2">
                    {level.points.map((point) => (
                      <li className="whitespace-pre-wrap text-sm" key={point.key}>
                        {point.description}
                        {point.requiredXp != null && ` · ${point.requiredXp} XP`}
                      </li>
                    ))}
                  </ul>
                </section>
              ))}
            </div>
          ),
        },
      ]}
    />
  );
}

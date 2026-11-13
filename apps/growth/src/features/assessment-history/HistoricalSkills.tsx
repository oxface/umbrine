import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import type { Assessment, Participant, SkillResult } from './api';
import { SourceField } from './SourceField';
const fields = [
  ['skillName', 'skillName'],
  ['category', 'category'],
  ['requiredLevel', 'required'],
  ['rubricReference', 'rubric'],
  ['sourceLocation', 'location'],
  ['narrative', 'narrative'],
  ['previousFindings', 'previous'],
  ['newEvidence', 'newEvidence'],
  ['remainingGaps', 'gaps'],
] as const;
export function HistoricalSkills({
  skills,
  participants,
  comparisons,
  editable,
  onChange,
}: {
  skills: SkillResult[];
  participants: Participant[];
  comparisons: Assessment['comparisons'];
  editable: boolean;
  onChange: (value: SkillResult[]) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  const update = (index: number, value: SkillResult) =>
    onChange(skills.map((item, n) => (n === index ? value : item)));
  return (
    <section className="min-w-0 space-y-4">
      <h2>{t(($) => $.skills)}</h2>
      <p className="text-sm">{t(($) => $.comparisonHelp)}</p>
      {skills.map((skill, index) => (
        <details
          key={skill.key}
          className="min-w-0 rounded-xl border border-border p-4"
          open={editable && !skill.skillName}
        >
          <summary className="cursor-pointer wrap-break-word font-medium">
            {skill.skillName || t(($) => $.skillName)} ·{' '}
            {t(
              ($) => $[comparisons.find((c) => c.skillKey === skill.key)?.comparison ?? 'unknown'],
            )}
          </summary>
          <div className="mt-4 min-w-0 space-y-4">
            {fields.map(([name, label]) => (
              <SourceField
                key={name}
                label={t(($) => $[label])}
                value={skill[name]}
                editable={editable}
                rows={
                  ['narrative', 'previousFindings', 'newEvidence', 'remainingGaps'].includes(name)
                    ? 5
                    : undefined
                }
                onChange={(value) => update(index, { ...skill, [name]: value })}
              />
            ))}
            <SourceField
              label={t(($) => $.assessed)}
              value={skill.assessedLevel ?? ''}
              editable={editable}
              onChange={(value) => update(index, { ...skill, assessedLevel: value || null })}
            />
            <div className="space-y-3">
              <h3>{t(($) => $.levels)}</h3>
              <p className="text-sm">{t(($) => $.levelHelp)}</p>
              {skill.levelOrder.map((label, n) => (
                <div key={n} className="flex min-w-0 items-end gap-2">
                  <div className="min-w-0 flex-1">
                    <SourceField
                      label={t(($) => $.levelLabel, { number: n + 1 })}
                      value={label}
                      editable={editable}
                      onChange={(value) =>
                        update(index, {
                          ...skill,
                          levelOrder: skill.levelOrder.map((l, p) => (p === n ? value : l)),
                        })
                      }
                    />
                  </div>
                  {editable && (
                    <Button
                      variant="outline"
                      onClick={() =>
                        update(index, {
                          ...skill,
                          levelOrder: skill.levelOrder.filter((_, p) => p !== n),
                        })
                      }
                    >
                      {t(($) => $.remove)}
                    </Button>
                  )}
                </div>
              ))}
              {editable && skill.levelOrder.length < 30 && (
                <Button
                  variant="outline"
                  onClick={() =>
                    update(index, {
                      ...skill,
                      levelOrder: [
                        ...skill.levelOrder,
                        t(($) => $.levelLabel, { number: skill.levelOrder.length + 1 }),
                      ],
                    })
                  }
                >
                  {t(($) => $.addLevel)}
                </Button>
              )}
            </div>
            <div className="space-y-3">
              <h3>{t(($) => $.contributions)}</h3>
              {skill.contributions.map((entry, n) => (
                <div
                  key={entry.participantKey}
                  className="space-y-3 rounded-lg border border-border p-3"
                >
                  <p>{participants.find((p) => p.key === entry.participantKey)?.name}</p>
                  <SourceField
                    label={t(($) => $.assessed)}
                    value={entry.assessedLevel ?? ''}
                    editable={editable}
                    onChange={(value) =>
                      update(index, {
                        ...skill,
                        contributions: skill.contributions.map((c, p) =>
                          p === n ? { ...c, assessedLevel: value || null } : c,
                        ),
                      })
                    }
                  />
                  <SourceField
                    label={t(($) => $.narrative)}
                    value={entry.narrative}
                    editable={editable}
                    rows={5}
                    onChange={(narrative) =>
                      update(index, {
                        ...skill,
                        contributions: skill.contributions.map((c, p) =>
                          p === n ? { ...c, narrative } : c,
                        ),
                      })
                    }
                  />
                  {editable && (
                    <Button
                      variant="outline"
                      onClick={() =>
                        update(index, {
                          ...skill,
                          contributions: skill.contributions.filter((_, p) => p !== n),
                        })
                      }
                    >
                      {t(($) => $.remove)}
                    </Button>
                  )}
                </div>
              ))}
              {editable &&
                participants.some(
                  (p) => !skill.contributions.some((c) => c.participantKey === p.key),
                ) && (
                  <FieldSelect
                    label={t(($) => $.addContribution)}
                    value=""
                    options={[
                      { value: '', label: t(($) => $.author) },
                      ...participants
                        .filter((p) => !skill.contributions.some((c) => c.participantKey === p.key))
                        .map((p) => ({ value: p.key, label: p.name || p.role })),
                    ]}
                    onChange={(participantKey) => {
                      if (participantKey)
                        update(index, {
                          ...skill,
                          contributions: [
                            ...skill.contributions,
                            { participantKey, assessedLevel: null, narrative: '' },
                          ],
                        });
                    }}
                  />
                )}
            </div>
            <div className="space-y-3">
              <h3>{t(($) => $.experience)}</h3>
              <p className="text-sm">{t(($) => $.experienceHelp)}</p>
              {skill.experience.map((entry, n) => (
                <div key={entry.key} className="space-y-3 rounded-lg border border-border p-3">
                  {editable ? (
                    <TextField
                      label={t(($) => $.xp)}
                      type="number"
                      min="0"
                      step="0.0001"
                      value={entry.xp === null ? '' : String(entry.xp)}
                      onChange={(text) => {
                        const xp = text === '' ? null : Number(text);
                        if (xp === null || Number.isFinite(xp))
                          update(index, {
                            ...skill,
                            experience: skill.experience.map((e, p) =>
                              p === n ? { ...e, xp } : e,
                            ),
                          });
                      }}
                    />
                  ) : (
                    <p className="text-sm">
                      {t(($) => $.xp)}: {entry.xp ?? '—'}
                    </p>
                  )}
                  {(
                    [
                      ['scope', 'scope'],
                      ['evidence', 'evidence'],
                      ['sourceLocation', 'location'],
                    ] as const
                  ).map(([name, label]) => (
                    <SourceField
                      key={name}
                      label={t(($) => $[label])}
                      value={entry[name]}
                      rows={name === 'sourceLocation' ? undefined : 4}
                      editable={editable}
                      onChange={(value) =>
                        update(index, {
                          ...skill,
                          experience: skill.experience.map((e, p) =>
                            p === n ? { ...e, [name]: value } : e,
                          ),
                        })
                      }
                    />
                  ))}
                  {editable && (
                    <Button
                      variant="outline"
                      onClick={() =>
                        update(index, {
                          ...skill,
                          experience: skill.experience.filter((_, p) => p !== n),
                        })
                      }
                    >
                      {t(($) => $.remove)}
                    </Button>
                  )}
                </div>
              ))}
              {editable && skill.experience.length < 100 && (
                <Button
                  variant="outline"
                  onClick={() =>
                    update(index, {
                      ...skill,
                      experience: [
                        ...skill.experience,
                        {
                          key: crypto.randomUUID(),
                          xp: null,
                          scope: '',
                          evidence: '',
                          sourceLocation: '',
                        },
                      ],
                    })
                  }
                >
                  {t(($) => $.addExperience)}
                </Button>
              )}
            </div>
            {editable && (
              <Button
                variant="outline"
                onClick={() => onChange(skills.filter((_, n) => n !== index))}
              >
                {t(($) => $.remove)}
              </Button>
            )}
          </div>
        </details>
      ))}
      {editable && skills.length < 500 && (
        <Button
          variant="outline"
          onClick={() =>
            onChange([
              ...skills,
              {
                key: crypto.randomUUID(),
                skillName: '',
                sourceLocation: '',
                category: '',
                requiredLevel: '',
                assessedLevel: null,
                rubricReference: '',
                narrative: '',
                previousFindings: '',
                newEvidence: '',
                remainingGaps: '',
                levelOrder: [],
                contributions: [],
                experience: [],
              },
            ])
          }
        >
          {t(($) => $.addSkill)}
        </Button>
      )}
    </section>
  );
}

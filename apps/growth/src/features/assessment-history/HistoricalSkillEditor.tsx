import { Trash2Icon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import type { Participant, SkillResult } from './api';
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

export function HistoricalSkillEditor({
  skill,
  participants,
  editable,
  onChange,
  onRemove,
}: {
  skill: SkillResult;
  participants: Participant[];
  editable: boolean;
  onChange: (value: SkillResult) => void;
  onRemove: () => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  const renderFields = (names: readonly string[]) =>
    fields
      .filter(([name]) => names.includes(name))
      .map(([name, label]) => (
        <SourceField
          key={name}
          name={`skill.${skill.key}.${name}`}
          label={t(($) => $[label])}
          value={skill[name]}
          editable={editable}
          rows={
            ['narrative', 'previousFindings', 'newEvidence', 'remainingGaps'].includes(name)
              ? 5
              : undefined
          }
          onChange={(value) => onChange({ ...skill, [name]: value })}
        />
      ));
  return (
    <div className="space-y-4">
      <RecordTabs
        label={skill.skillName || t(($) => $.skillName)}
        keepMounted
        items={[
          {
            value: 'result',
            label: t(($) => $.resultTab),
            content: (
              <div className="space-y-4">
                {renderFields(['skillName', 'category', 'requiredLevel'])}
                <SourceField
                  label={t(($) => $.assessed)}
                  value={skill.assessedLevel ?? ''}
                  editable={editable}
                  onChange={(value) => onChange({ ...skill, assessedLevel: value || null })}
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
                            onChange({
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
                            onChange({
                              ...skill,
                              levelOrder: skill.levelOrder.filter((_, p) => p !== n),
                            })
                          }
                        >
                          <Trash2Icon aria-hidden="true" />
                          {t(($) => $.remove)}
                        </Button>
                      )}
                    </div>
                  ))}
                  {editable && skill.levelOrder.length < 30 && (
                    <Button
                      variant="outline"
                      onClick={() =>
                        onChange({
                          ...skill,
                          levelOrder: [
                            ...skill.levelOrder,
                            t(($) => $.levelLabel, { number: skill.levelOrder.length + 1 }),
                          ],
                        })
                      }
                    >
                      <PlusIcon aria-hidden="true" />
                      {t(($) => $.addLevel)}
                    </Button>
                  )}
                </div>
              </div>
            ),
          },
          {
            value: 'evidence',
            label: t(($) => $.evidenceTab),
            content: (
              <div className="space-y-4">
                {renderFields(['narrative', 'previousFindings', 'newEvidence', 'remainingGaps'])}
              </div>
            ),
          },
          {
            value: 'contributions',
            label: t(($) => $.contributionsTab),
            count: skill.contributions.length,
            content: (
              <>
                {' '}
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
                          onChange({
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
                          onChange({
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
                            onChange({
                              ...skill,
                              contributions: skill.contributions.filter((_, p) => p !== n),
                            })
                          }
                        >
                          <Trash2Icon aria-hidden="true" />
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
                            .filter(
                              (p) => !skill.contributions.some((c) => c.participantKey === p.key),
                            )
                            .map((p) => ({ value: p.key, label: p.name || p.role })),
                        ]}
                        onChange={(participantKey) => {
                          if (participantKey)
                            onChange({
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
              </>
            ),
          },
          {
            value: 'experience',
            label: t(($) => $.experienceTab),
            count: skill.experience.length,
            content: (
              <>
                {' '}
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
                              onChange({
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
                            onChange({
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
                            onChange({
                              ...skill,
                              experience: skill.experience.filter((_, p) => p !== n),
                            })
                          }
                        >
                          <Trash2Icon aria-hidden="true" />
                          {t(($) => $.remove)}
                        </Button>
                      )}
                    </div>
                  ))}
                  {editable && skill.experience.length < 100 && (
                    <Button
                      variant="outline"
                      onClick={() =>
                        onChange({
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
                      <PlusIcon aria-hidden="true" />
                      {t(($) => $.addExperience)}
                    </Button>
                  )}
                </div>
              </>
            ),
          },
          {
            value: 'source',
            label: t(($) => $.sourceTab),
            content: (
              <div className="space-y-4">{renderFields(['rubricReference', 'sourceLocation'])}</div>
            ),
          },
        ]}
      />
      {editable && (
        <Button variant="outline" onClick={onRemove}>
          <Trash2Icon aria-hidden="true" />
          {t(($) => $.remove)}
        </Button>
      )}
    </div>
  );
}

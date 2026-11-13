import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { TextField } from '@umbrine/ui/components/text-field';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import type { Assessment, Content } from './api';
import { SourceField } from './SourceField';
import { HistoricalSkills } from './HistoricalSkills';
const headerFields = [
  ['title', 'name'],
  ['personName', 'personName'],
  ['currentPosition', 'currentPosition'],
  ['targetPosition', 'targetPosition'],
  ['context', 'context'],
  ['sourceName', 'sourceName'],
  ['sourceReference', 'sourceReference'],
  ['notes', 'notes'],
] as const;
export function AssessmentContent({
  content,
  comparisons,
  editable = false,
  onChange = () => {},
}: {
  content: Content;
  comparisons: Assessment['comparisons'];
  editable?: boolean;
  onChange?: (value: Content) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  return (
    <div className="space-y-6">
      <Card className="min-w-0">
        <CardHeader>
          <h2 className="m-0 text-base font-semibold">{t(($) => $.header)}</h2>
        </CardHeader>
        <CardContent className="grid gap-6">
          {headerFields.map(([name, label]) => (
            <SourceField
              key={name}
              label={t(($) => $[label])}
              value={content[name]}
              editable={editable}
              rows={name === 'notes' || name === 'context' ? 3 : undefined}
              onChange={(value) => onChange({ ...content, [name]: value })}
            />
          ))}
          {editable ? (
            <TextField
              type="date"
              label={t(($) => $.date)}
              value={content.asOf ?? ''}
              onChange={(value) => onChange({ ...content, asOf: value || null })}
            />
          ) : (
            content.asOf && <p>{content.asOf}</p>
          )}
        </CardContent>
      </Card>
      <section className="space-y-4">
        <h2>{t(($) => $.participants)}</h2>
        <p className="text-sm">{t(($) => $.participantHelp)}</p>
        {content.participants.map((participant, index) => (
          <div
            key={participant.key}
            className="grid gap-4 rounded-xl border border-border p-4 sm:grid-cols-2"
          >
            <SourceField
              label={t(($) => $.participantName)}
              value={participant.name}
              editable={editable}
              onChange={(name) =>
                onChange({
                  ...content,
                  participants: content.participants.map((item, n) =>
                    n === index ? { ...item, name } : item,
                  ),
                })
              }
            />
            <SourceField
              label={t(($) => $.role)}
              value={participant.role}
              editable={editable}
              onChange={(role) =>
                onChange({
                  ...content,
                  participants: content.participants.map((item, n) =>
                    n === index ? { ...item, role } : item,
                  ),
                })
              }
            />
            {editable && (
              <Button
                variant="outline"
                disabled={
                  content.skills.some((s) =>
                    s.contributions.some((c) => c.participantKey === participant.key),
                  ) || content.conclusions.some((c) => c.participantKey === participant.key)
                }
                onClick={() =>
                  onChange({
                    ...content,
                    participants: content.participants.filter((_, n) => n !== index),
                  })
                }
              >
                {t(($) => $.remove)}
              </Button>
            )}
          </div>
        ))}
        {editable && content.participants.length < 100 && (
          <Button
            variant="outline"
            onClick={() =>
              onChange({
                ...content,
                participants: [
                  ...content.participants,
                  { key: crypto.randomUUID(), name: '', role: '' },
                ],
              })
            }
          >
            {t(($) => $.addParticipant)}
          </Button>
        )}
      </section>
      <HistoricalSkills
        skills={content.skills}
        participants={content.participants}
        comparisons={comparisons}
        editable={editable}
        onChange={(skills) => onChange({ ...content, skills })}
      />
      <section className="space-y-4">
        <h2>{t(($) => $.conclusions)}</h2>
        {content.conclusions.map((entry, index) => (
          <details
            key={entry.key}
            className="min-w-0 rounded-xl border border-border p-4"
            open={editable && !entry.section}
          >
            <summary className="cursor-pointer wrap-break-word font-medium">
              {entry.section || t(($) => $.section)}
              {entry.participantKey &&
                ` · ${content.participants.find((p) => p.key === entry.participantKey)?.name ?? ''}`}
            </summary>
            <div className="mt-4 space-y-4">
              <SourceField
                label={t(($) => $.section)}
                value={entry.section}
                editable={editable}
                onChange={(section) =>
                  onChange({
                    ...content,
                    conclusions: content.conclusions.map((item, n) =>
                      n === index ? { ...item, section } : item,
                    ),
                  })
                }
              />
              {editable && (
                <FieldSelect
                  label={t(($) => $.author)}
                  value={entry.participantKey ?? ''}
                  options={[
                    { value: '', label: t(($) => $.unknownAuthor) },
                    ...content.participants.map((p) => ({ value: p.key, label: p.name || p.role })),
                  ]}
                  onChange={(participantKey) =>
                    onChange({
                      ...content,
                      conclusions: content.conclusions.map((item, n) =>
                        n === index ? { ...item, participantKey: participantKey || null } : item,
                      ),
                    })
                  }
                />
              )}
              <SourceField
                label={t(($) => $.conclusionText)}
                value={entry.text}
                editable={editable}
                rows={6}
                onChange={(text) =>
                  onChange({
                    ...content,
                    conclusions: content.conclusions.map((item, n) =>
                      n === index ? { ...item, text } : item,
                    ),
                  })
                }
              />
              <SourceField
                label={t(($) => $.location)}
                value={entry.sourceLocation}
                editable={editable}
                onChange={(sourceLocation) =>
                  onChange({
                    ...content,
                    conclusions: content.conclusions.map((item, n) =>
                      n === index ? { ...item, sourceLocation } : item,
                    ),
                  })
                }
              />
              {editable && (
                <Button
                  variant="outline"
                  onClick={() =>
                    onChange({
                      ...content,
                      conclusions: content.conclusions.filter((_, n) => n !== index),
                    })
                  }
                >
                  {t(($) => $.remove)}
                </Button>
              )}
            </div>
          </details>
        ))}
        {editable && content.conclusions.length < 200 && (
          <Button
            variant="outline"
            onClick={() =>
              onChange({
                ...content,
                conclusions: [
                  ...content.conclusions,
                  {
                    key: crypto.randomUUID(),
                    participantKey: null,
                    section: '',
                    text: '',
                    sourceLocation: '',
                  },
                ],
              })
            }
          >
            {t(($) => $.addConclusion)}
          </Button>
        )}
      </section>
      <section className="space-y-4">
        <h2>{t(($) => $.summaries)}</h2>
        <p className="text-sm">{t(($) => $.summaryHelp)}</p>
        {content.reportedSummaries.map((summary, index) => (
          <div
            key={index}
            className="grid min-w-0 gap-4 rounded-xl border border-border p-4 sm:grid-cols-2"
          >
            <SourceField
              label={t(($) => $.category)}
              value={summary.category}
              editable={editable}
              onChange={(category) =>
                onChange({
                  ...content,
                  reportedSummaries: content.reportedSummaries.map((item, n) =>
                    n === index ? { ...item, category } : item,
                  ),
                })
              }
            />
            {(['exceeds', 'meets', 'below', 'unassessed'] as const).map((name) =>
              editable ? (
                <TextField
                  key={name}
                  label={t(($) => $[name])}
                  type="number"
                  min="0"
                  step="1"
                  value={String(summary[name])}
                  onChange={(text) => {
                    const value = Number(text);
                    if (Number.isSafeInteger(value) && value >= 0)
                      onChange({
                        ...content,
                        reportedSummaries: content.reportedSummaries.map((item, n) =>
                          n === index ? { ...item, [name]: value } : item,
                        ),
                      });
                  }}
                />
              ) : (
                <p key={name} className="text-sm">
                  {t(($) => $[name])}: {summary[name]}
                </p>
              ),
            )}
            {editable && (
              <Button
                variant="outline"
                onClick={() =>
                  onChange({
                    ...content,
                    reportedSummaries: content.reportedSummaries.filter((_, n) => n !== index),
                  })
                }
              >
                {t(($) => $.remove)}
              </Button>
            )}
          </div>
        ))}
        {editable && content.reportedSummaries.length < 100 && (
          <Button
            variant="outline"
            onClick={() =>
              onChange({
                ...content,
                reportedSummaries: [
                  ...content.reportedSummaries,
                  { category: '', exceeds: 0, meets: 0, below: 0, unassessed: 0 },
                ],
              })
            }
          >
            {t(($) => $.addSummary)}
          </Button>
        )}
      </section>
    </div>
  );
}

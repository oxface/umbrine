import { Trash2Icon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { TextField } from '@umbrine/ui/components/text-field';
import { Button } from '@umbrine/ui/components/button';
import { AssessmentConclusions } from './AssessmentConclusions';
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
  section = 'all',
  selectedSkill,
  onSelectSkill,
}: {
  content: Content;
  section?: 'all' | 'overview' | 'skills' | 'conclusions';
  selectedSkill?: string;
  onSelectSkill?: (key?: string) => void;
  comparisons: Assessment['comparisons'];
  editable?: boolean;
  onChange?: (value: Content) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  return (
    <div className="space-y-6">
      {(section === 'all' || section === 'overview') && (
        <>
          <Card className="min-w-0">
            <CardHeader>
              <h2 className="m-0 text-base font-semibold">{t(($) => $.header)}</h2>
            </CardHeader>
            <CardContent className="grid gap-6">
              {headerFields.map(([name, label]) => (
                <SourceField
                  key={name}
                  name={name}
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
                  name={`participant.${participant.key}.name`}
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
                    <Trash2Icon aria-hidden="true" />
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
                <PlusIcon aria-hidden="true" />
                {t(($) => $.addParticipant)}
              </Button>
            )}
          </section>
        </>
      )}
      {(section === 'all' || section === 'skills') && (
        <HistoricalSkills
          selectedSkill={selectedSkill}
          onSelectSkill={onSelectSkill}
          skills={content.skills}
          participants={content.participants}
          comparisons={comparisons}
          editable={editable}
          onChange={(skills) => onChange({ ...content, skills })}
        />
      )}
      {(section === 'all' || section === 'conclusions') && (
        <AssessmentConclusions
          entries={content.conclusions}
          participants={content.participants}
          editable={editable}
          onChange={(conclusions) => onChange({ ...content, conclusions })}
        />
      )}
      {(section === 'all' || section === 'overview') && (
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
                  <Trash2Icon aria-hidden="true" />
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
              <PlusIcon aria-hidden="true" />
              {t(($) => $.addSummary)}
            </Button>
          )}
        </section>
      )}
    </div>
  );
}

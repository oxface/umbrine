import { PlusIcon, Trash2Icon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import {
  Accordion,
  AccordionItem,
  AccordionTrigger,
  AccordionContent,
} from '@umbrine/ui/components/accordion';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { SourceField } from './SourceField';
import type { Content, Participant } from './api';

export function AssessmentConclusions({
  entries,
  participants,
  editable,
  onChange,
}: {
  entries: Content['conclusions'];
  participants: Participant[];
  editable: boolean;
  onChange: (entries: Content['conclusions']) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  const [open, setOpen] = useState<string[]>(() =>
    entries.filter((entry) => !entry.section).map((entry) => entry.key),
  );
  const update = (index: number, patch: Partial<Content['conclusions'][number]>) =>
    onChange(
      entries.map((entry, position) => (position === index ? { ...entry, ...patch } : entry)),
    );
  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="m-0">{t(($) => $.conclusions)}</h2>
        {editable && entries.length < 200 && (
          <Button
            variant="outline"
            onClick={() => {
              const key = crypto.randomUUID();
              onChange([
                ...entries,
                { key, participantKey: null, section: '', text: '', sourceLocation: '' },
              ]);
              setOpen((values) => [...values, key]);
            }}
          >
            <PlusIcon aria-hidden="true" />
            {t(($) => $.addConclusion)}
          </Button>
        )}
      </div>
      <Accordion multiple value={open} onValueChange={setOpen}>
        {entries.map((entry, index) => (
          <AccordionItem key={entry.key} value={entry.key}>
            <AccordionTrigger>
              {entry.section || t(($) => $.section)}
              {entry.participantKey &&
                ` · ${participants.find((person) => person.key === entry.participantKey)?.name ?? ''}`}
            </AccordionTrigger>
            <AccordionContent className="space-y-4">
              <SourceField
                name={`conclusion.${entry.key}.section`}
                label={t(($) => $.section)}
                value={entry.section}
                editable={editable}
                onChange={(section) => update(index, { section })}
              />
              {editable && (
                <FieldSelect
                  label={t(($) => $.author)}
                  value={entry.participantKey ?? ''}
                  options={[
                    { value: '', label: t(($) => $.unknownAuthor) },
                    ...participants.map((person) => ({
                      value: person.key,
                      label: person.name || person.role,
                    })),
                  ]}
                  onChange={(participantKey) =>
                    update(index, { participantKey: participantKey || null })
                  }
                />
              )}
              <SourceField
                label={t(($) => $.conclusionText)}
                value={entry.text}
                rows={6}
                editable={editable}
                onChange={(text) => update(index, { text })}
              />
              <SourceField
                label={t(($) => $.location)}
                value={entry.sourceLocation}
                editable={editable}
                onChange={(sourceLocation) => update(index, { sourceLocation })}
              />
              {editable && (
                <Button
                  variant="outline"
                  onClick={() => {
                    onChange(entries.filter((item) => item.key !== entry.key));
                    setOpen((values) => values.filter((key) => key !== entry.key));
                  }}
                >
                  <Trash2Icon aria-hidden="true" />
                  {t(($) => $.remove)}
                </Button>
              )}
            </AccordionContent>
          </AccordionItem>
        ))}
      </Accordion>
    </section>
  );
}

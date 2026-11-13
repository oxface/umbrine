import { Trash2Icon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { SavedValue } from './SavedValue';
import type { ObjectiveContent } from './api';
export function ProgressEntries({
  entries,
  editable = false,
  onChange,
}: {
  entries: ObjectiveContent['progress'];
  editable?: boolean;
  onChange?: (entries: ObjectiveContent['progress']) => void;
}) {
  const { t } = useTranslation('roadmap');
  if (!onChange)
    return (
      <section className="space-y-4">
        <h2>{t(($) => $.progress)}</h2>
        <p className="text-sm">{t(($) => $.evidenceHelp)}</p>
        {!entries.length && <p>{t(($) => $.noProgress)}</p>}
        {entries.map((entry) => (
          <article key={entry.key} className="space-y-3 rounded-xl border border-border p-4">
            <h3>{entry.recordedOn}</h3>
            <p className="whitespace-pre-wrap wrap-break-word">{entry.notes}</p>
            {entry.evidence.map((evidence, index) => (
              <dl key={index} className="space-y-3 border-t border-border pt-3">
                <SavedValue label={t(($) => $.evidenceLabel)} value={evidence.label} />
                <SavedValue label={t(($) => $.evidenceUrl)} value={evidence.url} />
                <SavedValue label={t(($) => $.evidenceText)} value={evidence.suppliedText} />
              </dl>
            ))}
          </article>
        ))}
      </section>
    );

  const replace = (index: number, change: Partial<ObjectiveContent['progress'][number]>) =>
    onChange(
      entries.map((entry, position) => (position === index ? { ...entry, ...change } : entry)),
    );
  return (
    <section className="space-y-4">
      <h2>{t(($) => $.progress)}</h2>
      <p className="text-sm">{t(($) => $.evidenceHelp)}</p>
      {entries.map((entry, index) => (
        <fieldset
          key={entry.key}
          disabled={!editable}
          className="grid min-w-0 gap-4 rounded-xl border border-border p-4 sm:p-6"
        >
          <legend className="px-2 text-sm font-medium">
            {entry.recordedOn || t(($) => $.progressNotes)}
          </legend>
          <TextField
            type="date"
            label={t(($) => $.recordedOn)}
            value={entry.recordedOn}
            disabled={!editable}
            onChange={(recordedOn) => replace(index, { recordedOn })}
          />
          <TextField
            label={t(($) => $.progressNotes)}
            rows={5}
            value={entry.notes}
            disabled={!editable}
            onChange={(notes) => replace(index, { notes })}
          />
          {entry.evidence.map((evidence, evidenceIndex) => {
            const update = (change: Partial<typeof evidence>) =>
              replace(index, {
                evidence: entry.evidence.map((item, position) =>
                  position === evidenceIndex ? { ...item, ...change } : item,
                ),
              });
            return (
              <div key={evidenceIndex} className="grid gap-3 rounded-lg border border-border p-3">
                <TextField
                  label={t(($) => $.evidenceLabel)}
                  value={evidence.label}
                  disabled={!editable}
                  onChange={(label) => update({ label })}
                />
                <TextField
                  label={t(($) => $.evidenceUrl)}
                  value={evidence.url ?? ''}
                  disabled={!editable}
                  onChange={(url) => update({ url: url || null })}
                />
                <TextField
                  label={t(($) => $.evidenceText)}
                  rows={6}
                  value={evidence.suppliedText}
                  disabled={!editable}
                  onChange={(suppliedText) => update({ suppliedText })}
                />
                {editable && (
                  <Button
                    type="button"
                    variant="outline"
                    className="justify-self-start"
                    onClick={() =>
                      replace(index, {
                        evidence: entry.evidence.filter(
                          (_, position) => position !== evidenceIndex,
                        ),
                      })
                    }
                  >
                    <Trash2Icon aria-hidden="true" />
                    {t(($) => $.removeEvidence)}
                  </Button>
                )}
              </div>
            );
          })}
          {editable && (
            <div className="flex flex-wrap gap-3">
              <Button
                type="button"
                variant="outline"
                disabled={entry.evidence.length >= 20}
                onClick={() =>
                  replace(index, {
                    evidence: [...entry.evidence, { label: '', url: null, suppliedText: '' }],
                  })
                }
              >
                <PlusIcon aria-hidden="true" />
                {t(($) => $.addEvidence)}
              </Button>
              <Button
                type="button"
                variant="outline"
                onClick={() => onChange(entries.filter((_, position) => position !== index))}
              >
                <Trash2Icon aria-hidden="true" />
                {t(($) => $.removeProgress)}
              </Button>
            </div>
          )}
        </fieldset>
      ))}
      {editable && (
        <Button
          type="button"
          variant="outline"
          disabled={entries.length >= 200}
          onClick={() => {
            const today = new Date();
            const recordedOn = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}-${String(today.getDate()).padStart(2, '0')}`;
            onChange([
              ...entries,
              { key: crypto.randomUUID(), recordedOn, notes: '', evidence: [] },
            ]);
          }}
        >
          <PlusIcon aria-hidden="true" />
          {t(($) => $.addProgress)}
        </Button>
      )}
    </section>
  );
}

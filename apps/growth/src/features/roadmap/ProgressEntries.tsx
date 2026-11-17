import { Trash2Icon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { SavedValue } from './SavedValue';
import { EvidenceFields } from '../evidence/EvidenceFields';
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
          <EvidenceFields
            value={entry.evidence}
            editable={editable}
            onChange={(evidence) => replace(index, { evidence })}
          />
          {editable && (
            <div className="flex flex-wrap gap-3">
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

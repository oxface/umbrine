import { useTranslation } from '@umbrine/i18n';
import { SavedValue } from './SavedValue';
import type { ObjectiveContent } from './api';

export function ProgressEvidence({ entries }: { entries: ObjectiveContent['progress'] }) {
  const { t } = useTranslation('roadmap');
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
}

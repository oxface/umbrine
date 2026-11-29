import { Trash2Icon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { SavedValue } from '@umbrine/growth-objective-work';
import type { ObjectiveContent } from '../roadmap/api';
type Evidence = ObjectiveContent['progress'][number]['evidence'];

export function EvidenceFields({
  value,
  editable = false,
  onChange,
}: {
  value: Evidence;
  editable?: boolean;
  onChange?: (value: Evidence) => void;
}) {
  const { t } = useTranslation('roadmap');
  return (
    <section className="space-y-4">
      <p className="text-sm text-muted-foreground">{t(($) => $.evidenceHelp)}</p>
      {value.map((evidence, index) => {
        const update = (change: Partial<typeof evidence>) =>
          onChange?.(value.map((item, i) => (i === index ? { ...item, ...change } : item)));
        return editable && onChange ? (
          <div key={index} className="grid gap-3 rounded-lg border border-border p-3">
            <TextField
              label={t(($) => $.evidenceLabel)}
              value={evidence.label}
              onChange={(label) => update({ label })}
            />
            <TextField
              label={t(($) => $.evidenceUrl)}
              value={evidence.url ?? ''}
              onChange={(url) => update({ url: url || null })}
            />
            <TextField
              label={t(($) => $.evidenceText)}
              rows={6}
              value={evidence.suppliedText}
              onChange={(suppliedText) => update({ suppliedText })}
            />
            <Button
              type="button"
              variant="outline"
              className="justify-self-start"
              onClick={() => onChange(value.filter((_, i) => i !== index))}
            >
              <Trash2Icon aria-hidden="true" />
              {t(($) => $.removeEvidence)}
            </Button>
          </div>
        ) : (
          <dl key={index} className="space-y-3 border-t border-border pt-3">
            <SavedValue label={t(($) => $.evidenceLabel)} value={evidence.label} />
            <SavedValue label={t(($) => $.evidenceUrl)} value={evidence.url} />
            <SavedValue label={t(($) => $.evidenceText)} value={evidence.suppliedText} />
          </dl>
        );
      })}
      {editable && onChange && (
        <Button
          type="button"
          variant="outline"
          disabled={value.length >= 20}
          onClick={() => onChange([...value, { label: '', url: null, suppliedText: '' }])}
        >
          <PlusIcon aria-hidden="true" />
          {t(($) => $.addEvidence)}
        </Button>
      )}
    </section>
  );
}

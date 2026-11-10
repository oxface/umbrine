import { PlusIcon, Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import type { InterviewEvidence, InterviewSession } from './api';

/** All entries remain independent; revisiting a question never merges or replaces earlier observations. */
export function InterviewNotesEditor({
  session,
  notes,
  label,
  canAdd,
  onAdd,
  onChange,
  onRemove,
}: {
  session: InterviewSession;
  notes: readonly InterviewEvidence[];
  label: string;
  canAdd: boolean;
  onAdd: (text: string) => void;
  onChange: (id: string, text: string) => void;
  onRemove: (id: string) => void;
}) {
  const { t } = useTranslation('hiring');
  const primary = notes[0];
  const noteField = (note: InterviewEvidence | undefined, index: number) => (
    <div className="grid min-w-0 gap-2">
      <TextField
        label={index === 0 ? label : t(($) => $['interviews.evidenceNumber'], { count: index + 1 })}
        rows={index === 0 ? 5 : 3}
        className="[&_textarea]:min-h-24 [&_textarea]:max-h-44 [&_textarea]:field-sizing-fixed"
        maxLength={32000}
        disabled={!note && !canAdd}
        value={note?.text ?? ''}
        onChange={(text) => (note ? onChange(note.id, text) : onAdd(text))}
      />
      {note && (
        <div className="flex flex-wrap items-center justify-between gap-2">
          {note.criterionSlug && (
            <span className="text-xs text-muted-foreground">
              {session.criteria.find((item) => item.slug === note.criterionSlug)?.content.name}
            </span>
          )}
          <Button variant="ghost" size="sm" onClick={() => onRemove(note.id)}>
            <Trash2Icon aria-hidden="true" />
            {t(($) => $['interviews.removeEvidence'])}
          </Button>
        </div>
      )}
    </div>
  );
  return (
    <div className="grid min-w-0 gap-5">
      {/* The primary input keeps its identity when the first keystroke creates its evidence row. */}
      {noteField(primary, 0)}
      {notes.slice(1).map((note, index) => (
        <div key={note.id}>{noteField(note, index + 1)}</div>
      ))}
      {primary && (
        <Button
          variant="outline"
          className="justify-self-start"
          disabled={!canAdd}
          onClick={() => onAdd('')}
        >
          <PlusIcon aria-hidden="true" />
          {t(($) => $['interviews.addEvidence'])}
        </Button>
      )}
      {!canAdd && (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['interviews.notesLimit'])}</p>
      )}
    </div>
  );
}

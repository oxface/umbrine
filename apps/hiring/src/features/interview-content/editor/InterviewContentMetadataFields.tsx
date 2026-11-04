import { useId } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Input } from '@umbrine/ui/components/input';
import { Textarea } from '@umbrine/ui/components/textarea';
import type { InterviewContentEditor } from './useInterviewContentEditor';

export function InterviewContentMetadataFields({ editor }: { editor: InterviewContentEditor }) {
  const { t } = useTranslation('hiring');
  const id = useId();
  const text = editor.content.text;
  return (
    <div className="grid gap-5">
      <div className="grid gap-2">
        <label htmlFor={id}>{t(($) => $['content.estimatedMinutes'])}</label>
        <Input
          id={id}
          type="number"
          min={1}
          max={1440}
          step={1}
          disabled={!editor.editable}
          value={text.estimatedMinutes ?? ''}
          onChange={(event) => {
            const raw = event.currentTarget.value;
            const minutes = raw === '' ? null : Number(raw);
            if (minutes === null || (Number.isInteger(minutes) && minutes >= 1 && minutes <= 1440))
              editor.update({ ...editor.content, text: { ...text, estimatedMinutes: minutes } });
          }}
          aria-describedby={`${id}-help`}
        />
        <p id={`${id}-help`} className="m-0 text-xs text-muted-foreground">
          {t(($) => $['content.durationHelp'])}
        </p>
      </div>
      <div className="grid gap-2">
        <label htmlFor={`${id}-context`}>{t(($) => $['technology.context'])}</label>
        <Textarea
          id={`${id}-context`}
          rows={3}
          maxLength={8000}
          value={text.technologyContext ?? ''}
          disabled={!editor.editable}
          onChange={(event) =>
            editor.update({
              ...editor.content,
              text: { ...text, technologyContext: event.currentTarget.value },
            })
          }
          aria-describedby={`${id}-context-help`}
        />
        <p id={`${id}-context-help`} className="m-0 text-xs text-muted-foreground">
          {t(($) => $['technology.contentHelp'])}
        </p>
      </div>
    </div>
  );
}

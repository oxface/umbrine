import { RefreshCwIcon, RotateCcwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { OpeningTypePicker } from './OpeningTypePicker';
import type { OpeningEditor } from './useOpeningEditor';

export function OpeningTypeSetup({
  organizationSlug,
  editor,
  canViewSources,
}: {
  organizationSlug: string;
  editor: OpeningEditor;
  canViewSources: boolean;
}) {
  const { t } = useTranslation('hiring');
  const {
    content,
    record: { source },
  } = editor;
  return (
    <div className="grid gap-3">
      <h3 className="m-0 text-sm font-semibold">{t(($) => $['openings.type'])}</h3>
      <p className="m-0 text-sm">
        {source.typeName
          ? `${source.typeName} · ${t(($) => $['revision'], { number: source.typeRevision ?? 0 })} · ${t(($) => $[source.typeIsPublished ? 'published' : 'draft'])}`
          : t(($) => $['openings.noType'])}
      </p>
      {editor.editable && (
        <SaveStatus
          state={
            editor.error ? 'error' : editor.pending ? 'saving' : editor.dirty ? 'unsaved' : 'saved'
          }
        />
      )}
      <ErrorMessage error={editor.error} />
      {editor.save.error && (
        <Button
          variant="outline"
          className="justify-self-start"
          disabled={editor.pending}
          onClick={editor.retry}
        >
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $['openings.retrySave'])}
        </Button>
      )}
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['workflow.openingTypeHelp'])}</p>
      {editor.editable && canViewSources && (
        <OpeningTypePicker
          organizationSlug={organizationSlug}
          disabled={editor.pending}
          onSelect={(openingType) => editor.update({ ...content, openingType })}
        />
      )}
      {editor.editable && canViewSources && content.openingType && (
        <Button
          variant="outline"
          className="justify-self-start"
          disabled={editor.pending}
          onClick={() => editor.update({ ...content, openingType: null })}
        >
          <RotateCcwIcon aria-hidden="true" />
          {t(($) => $['openings.clearType'])}
        </Button>
      )}
    </div>
  );
}

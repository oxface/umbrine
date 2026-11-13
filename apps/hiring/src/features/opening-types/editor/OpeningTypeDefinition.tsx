import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Button } from '@umbrine/ui/components/button';
import type { OpeningTypeEditor } from './useOpeningTypeEditor';
import { OpeningTypeScope } from './OpeningTypeScope';

export function OpeningTypeDefinition({
  organizationSlug,
  editor,
  canViewCriteria,
}: {
  organizationSlug: string;
  editor: OpeningTypeEditor;
  canViewCriteria: boolean;
}) {
  const { t } = useTranslation('hiring');
  const { editable } = editor;
  return (
    <Card role="region" aria-label={t(($) => $['editor'])} className="min-w-0">
      <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{t(($) => $['editor'])}</h2>
        {editable && (
          <SaveStatus
            state={
              editor.save.error
                ? 'error'
                : editor.save.isPending
                  ? 'saving'
                  : editor.dirty
                    ? 'unsaved'
                    : 'saved'
            }
          />
        )}
      </CardHeader>
      <CardContent className="grid min-w-0 gap-6">
        <ErrorMessage error={editor.error} />
        {editor.save.error && (
          <Button className="justify-self-start" variant="outline" onClick={editor.retry}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['saveAgain'])}
          </Button>
        )}
        <editor.form.Field name="content.name">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['types.name'])}
              disabled={!editable}
              maxLength={200}
            />
          )}
        </editor.form.Field>
        <editor.form.Field name="content.description">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['description'])}
              disabled={!editable}
              rows={4}
              maxLength={8000}
            />
          )}
        </editor.form.Field>
        <editor.form.Field name="content.backgroundNotes">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['context'])}
              description={t(($) => $['types.backgroundHelp'])}
              disabled={!editable}
              rows={4}
              maxLength={16000}
            />
          )}
        </editor.form.Field>
        <OpeningTypeScope
          organizationSlug={organizationSlug}
          editor={editor}
          canViewCriteria={canViewCriteria}
        />
      </CardContent>
    </Card>
  );
}

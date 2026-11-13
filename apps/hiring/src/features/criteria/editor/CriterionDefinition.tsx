import { PlusIcon, Trash2Icon, RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { TextField } from '@umbrine/ui/components/text-field';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import type { CriterionEditor } from './useCriterionEditor';
import type { Draft } from '../api';

export function CriterionDefinition({ editor }: { editor: CriterionEditor }) {
  const { t } = useTranslation('hiring');
  const { content, editable, update } = editor;
  return (
    <Card className="min-w-0" role="region" aria-label={t(($) => $['editor'])}>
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
      <CardContent className="grid gap-6">
        <ErrorMessage error={editor.error} />
        {editor.save.error && (
          <Button variant="outline" onClick={editor.retry}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['saveAgain'])}
          </Button>
        )}
        <editor.form.Field name="content.name">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['criterionName'])}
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
              maxLength={8000}
              rows={4}
            />
          )}
        </editor.form.Field>
        <editor.form.Field name="context">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['context'])}
              description={t(($) => $['contextHelp'])}
              disabled={!editable}
              maxLength={16000}
              rows={5}
            />
          )}
        </editor.form.Field>
        <section className="grid gap-5" aria-label={t(($) => $['rubric'])}>
          <h3 className="m-0 text-sm font-semibold">{t(($) => $['rubric'])}</h3>
          {content.levels.map((item, index) => (
            <RubricLevelEditor
              key={index}
              item={item}
              editable={editable}
              canRemove={content.levels.length > 2}
              update={(replacement) =>
                update({
                  ...content,
                  levels: content.levels.map((previous, position) =>
                    position === index ? replacement : previous,
                  ),
                })
              }
              remove={() =>
                update({
                  ...content,
                  levels: content.levels.filter((_, position) => position !== index),
                })
              }
            />
          ))}
          {editable && (
            <Button
              className="justify-self-start"
              variant="outline"
              disabled={content.levels.length >= 10}
              onClick={() =>
                update({
                  ...content,
                  levels: [
                    ...content.levels,
                    {
                      key: `level-${crypto.randomUUID().slice(0, 8)}`,
                      label: t(($) => $['newLevelLabel']),
                      description: '',
                    },
                  ],
                })
              }
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $['addLevel'])}
            </Button>
          )}
        </section>
      </CardContent>
    </Card>
  );
}

function RubricLevelEditor({
  item,
  editable,
  canRemove,
  update,
  remove,
}: {
  item: Draft['levels'][number];
  editable: boolean;
  canRemove: boolean;
  update: (level: Draft['levels'][number]) => void;
  remove: () => void;
}) {
  const { t } = useTranslation('hiring');
  return (
    <fieldset
      className="grid min-w-0 gap-4 rounded-lg border border-border p-4 pt-5 sm:p-5"
      disabled={!editable}
    >
      <legend className="max-w-full wrap-break-word px-2 text-sm font-medium">{item.label}</legend>
      <TextField
        label={t(($) => $['levelLabel'])}
        disabled={!editable}
        maxLength={100}
        value={item.label}
        onChange={(label) => update({ ...item, label })}
      />
      <TextField
        label={t(($) => $['levelDescription'], { level: item.label })}
        disabled={!editable}
        maxLength={8000}
        rows={3}
        value={item.description}
        onChange={(description) => update({ ...item, description })}
      />
      {editable && (
        <Button
          className="justify-self-start"
          variant="ghost"
          size="sm"
          disabled={!canRemove}
          onClick={remove}
        >
          <Trash2Icon aria-hidden="true" />
          {t(($) => $['removeLevel'], { level: item.label })}
        </Button>
      )}
    </fieldset>
  );
}

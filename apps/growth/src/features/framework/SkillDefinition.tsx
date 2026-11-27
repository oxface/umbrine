import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import type { SkillEditorState } from './useSkillEditor';
import { SkillRubric } from './SkillRubric';
import { TagChoices } from './TagChoices';
export function SkillDefinition({
  editor,
  maintain,
  tagAssistance,
}: {
  editor: SkillEditorState;
  maintain: boolean;
  tagAssistance?: ReactNode;
}) {
  const { t } = useTranslation('growth');
  return (
    <Card className="min-w-0" role="region" aria-label={t(($) => $.editor)}>
      <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{t(($) => $.editor)}</h2>
      </CardHeader>
      <CardContent className="grid gap-6">
        <ErrorMessage error={editor.error ?? editor.tags.error} />
        <editor.form.Field name="content.name">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.name)}
              maxLength={200}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
        <editor.form.Field name="content.description">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.description)}
              maxLength={16000}
              rows={4}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
        <section className="grid gap-3" aria-label={t(($) => $.tagsForSkill)}>
          <div className="flex flex-wrap items-center justify-between gap-2">
            <h3 className="m-0 text-sm font-semibold">{t(($) => $.tagsForSkill)}</h3>
            {tagAssistance}
          </div>
          <TagChoices
            tags={editor.tags.data ?? []}
            selected={editor.selectedTags}
            disabled={!maintain || editor.record.isArchived || editor.dirty || editor.pending}
            onChange={editor.setTags}
          />
        </section>
        <SkillRubric
          levels={editor.content.levels}
          update={(levels) => editor.update({ ...editor.content, levels })}
          editable={editor.editable}
        />
      </CardContent>
    </Card>
  );
}

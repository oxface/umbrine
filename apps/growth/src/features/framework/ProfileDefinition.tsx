import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { EditorStatus } from '@/shared/EditorStatus';
import type { useProfileEditor } from './useProfileEditor';
import { ProfileRequirementPicker, RequirementLabel } from './ProfileRequirementPicker';
export function ProfileDefinition({
  organizationSlug,
  editor,
}: {
  organizationSlug: string;
  editor: ReturnType<typeof useProfileEditor>;
}) {
  const { t } = useTranslation('growth');
  return (
    <Card className="min-w-0" role="region" aria-label={t(($) => $.editor)}>
      <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{t(($) => $.editor)}</h2>
        <EditorStatus
          showStatus={editor.record.draft !== null}
          dirty={editor.dirty}
          pending={editor.pending}
          error={editor.error}
          saveError={editor.save.error}
          retry={editor.retry}
          reload={() => editor.reload.mutate()}
        />
      </CardHeader>
      <CardContent className="grid gap-6">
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
        <section className="grid gap-4" aria-label={t(($) => $.requirements)}>
          <h3 className="m-0 text-sm font-semibold">{t(($) => $.requirements)}</h3>
          {editor.content.requirements.map((requirement, index) => (
            <div
              key={requirement.skillSlug}
              className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-border p-4"
            >
              <RequirementLabel organizationSlug={organizationSlug} requirement={requirement} />
              {editor.editable && (
                <Button
                  variant="ghost"
                  onClick={() =>
                    editor.update({
                      ...editor.content,
                      requirements: editor.content.requirements.filter((_, n) => n !== index),
                    })
                  }
                >
                  {t(($) => $.removeRequirement)}
                </Button>
              )}
            </div>
          ))}
          {editor.editable && (
            <ProfileRequirementPicker
              organizationSlug={organizationSlug}
              requirements={editor.content.requirements}
              onAdd={(requirement) =>
                editor.update({
                  ...editor.content,
                  requirements: [...editor.content.requirements, requirement],
                })
              }
            />
          )}
        </section>
      </CardContent>
    </Card>
  );
}

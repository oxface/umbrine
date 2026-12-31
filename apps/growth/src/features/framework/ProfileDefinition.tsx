import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import type { useProfileEditor } from './useProfileEditor';
import { ProfileRequirements } from './ProfileRequirements';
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
        <ProfileRequirements
          organizationSlug={organizationSlug}
          requirements={editor.content.requirements}
          labels={(editor.record.draft ?? editor.record.published)?.requirements ?? []}
          editable={editor.editable}
          onChange={(requirements) => editor.update({ ...editor.content, requirements })}
        />
      </CardContent>
    </Card>
  );
}

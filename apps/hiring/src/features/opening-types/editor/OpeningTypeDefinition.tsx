import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Button } from '@umbrine/ui/components/button';
import type { OpeningTypeEditor } from './useOpeningTypeEditor';
import { CriterionRevisionPicker } from '../../../shared/criteria/CriterionRevisionPicker';
import { CriterionScopeItem } from './CriterionScopeItem';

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
  const { content, update, editable } = editor;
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
        <section className="grid min-w-0 gap-5" aria-label={t(($) => $['types.scope'])}>
          <div className="grid gap-2">
            <h3 className="m-0 text-base font-semibold">{t(($) => $['types.scope'])}</h3>
            <p className="m-0 text-sm text-muted-foreground">{t(($) => $['types.scopeHelp'])}</p>
          </div>
          <ol className="m-0 grid list-none gap-4 p-0">
            {content.criteria.map((reference, index) => (
              <CriterionScopeItem
                key={reference.criterionSlug}
                organizationSlug={organizationSlug}
                reference={reference}
                canChangeReference={editable}
                first={index === 0}
                last={index === content.criteria.length - 1}
                onChange={(revision) =>
                  update({
                    ...content,
                    criteria: content.criteria.map((x, i) =>
                      i === index ? { ...x, revision } : x,
                    ),
                  })
                }
                onRemove={() =>
                  update({ ...content, criteria: content.criteria.filter((_, i) => i !== index) })
                }
                onMove={(direction) => {
                  const criteria = [...content.criteria];
                  [criteria[index], criteria[index + direction]] = [
                    criteria[index + direction],
                    criteria[index],
                  ];
                  update({ ...content, criteria });
                }}
              />
            ))}
          </ol>
          {!content.criteria.length && (
            <p className="m-0 text-sm text-muted-foreground">{t(($) => $['types.noSelection'])}</p>
          )}
          {editable &&
            (canViewCriteria ? (
              <CriterionRevisionPicker
                organizationSlug={organizationSlug}
                selected={content.criteria}
                disabled={content.criteria.length >= 100}
                onAdd={(reference) =>
                  update({ ...content, criteria: [...content.criteria, reference] })
                }
              />
            ) : (
              <p className="m-0 text-sm">{t(($) => $['types.criteriaPermission'])}</p>
            ))}
        </section>
      </CardContent>
    </Card>
  );
}

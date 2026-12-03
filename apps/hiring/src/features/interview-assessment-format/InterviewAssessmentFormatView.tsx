import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { RefreshCwIcon, SaveIcon } from 'lucide-react';
import {
  useFormatDefaultsEditor,
  useFormatDefaultsQuery,
  type FormatDefaultsEditorOptions,
} from './useFormatDefaultsEditor';

export function InterviewAssessmentFormatView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const { defaultsQuery, queryKey, editorKey } = useFormatDefaultsQuery(organizationSlug);

  return (
    <PageLayout>
      <header className="grid gap-3">
        <h1 className="m-0">{t(($) => $['assessmentFormat.title'])}</h1>
        <p className="m-0 max-w-3xl text-muted-foreground">
          {t(($) => $['assessmentFormat.description'])}
        </p>
      </header>
      <Card>
        <CardContent className="grid gap-4">
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['assessmentFormat.help'])}
          </p>
          <QueryContent state={defaultsQuery} loading={t(($) => $['assessmentFormat.loading'])}>
            {(defaults) => (
              <FormatDefaultsEditor
                key={editorKey}
                initial={defaults}
                organizationSlug={organizationSlug}
                queryKey={queryKey}
                fetchDefaults={async () => {
                  const result = await defaultsQuery.refetch();
                  return result.isSuccess ? result.data : undefined;
                }}
              />
            )}
          </QueryContent>
        </CardContent>
      </Card>
    </PageLayout>
  );
}

function FormatDefaultsEditor(options: FormatDefaultsEditorOptions) {
  const { t } = useTranslation('hiring');
  const { form, dirty, pending, save, reload, submit } = useFormatDefaultsEditor(options);

  return (
    <form
      className="grid gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        submit();
      }}
    >
      <ErrorMessage error={save.error} />
      <fieldset disabled={pending} className="m-0 grid min-w-0 gap-4 border-0 p-0">
        <form.Field name="overallSummary">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['assessmentFormat.overallSummary'])}
              rows={5}
              maxLength={16000}
            />
          )}
        </form.Field>
        <form.Field name="criterionFinding">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['assessmentFormat.criterionFinding'])}
              description={t(($) => $['assessmentFormat.criterionHelp'])}
              rows={5}
              maxLength={16000}
            />
          )}
        </form.Field>
      </fieldset>
      <div className="flex flex-wrap items-center gap-2">
        <Button type="submit" disabled={!dirty || pending}>
          <SaveIcon aria-hidden="true" />
          {t(($) => $['assessmentFormat.save'])}
        </Button>
        {save.error && (
          <Button type="button" variant="outline" disabled={pending} onClick={reload}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['assessmentFormat.reload'])}
          </Button>
        )}
        {save.isPending && <SaveStatus state="saving" />}
        {save.isSuccess && !dirty && (
          <SaveStatus state="saved" label={t(($) => $['assessmentFormat.saved'])} />
        )}
      </div>
    </form>
  );
}

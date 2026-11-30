import { useForm, useSelector } from '@tanstack/react-form';
import { RefreshCwIcon, SaveIcon, SendIcon, SparklesIcon } from 'lucide-react';
import { useId, useLayoutEffect, useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormMarkdownField } from '@umbrine/ui/components/form-markdown-field';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { HandbookDraftAssistant } from './HandbookDraftAssistant';
import { HandbookReviewControls } from './HandbookReviewControls';
import { MarkdownFileInput, maxMarkdownLength } from './MarkdownFileInput';
import type { HandbookPageDraft } from './api';
import { publicationState } from './presentation';
import type { useHandbookDraft } from './useHandbookAuthoring';

function formValues(page: HandbookPageDraft) {
  return {
    title: page.title,
    section: page.section,
    position: String(page.position),
    markdown: page.markdown,
    version: page.version,
  };
}

function isConflict(error: Error | null) {
  return error instanceof ApiError && error.status === 409;
}

export function HandbookDraftEditor({
  organizationSlug,
  page,
  canManageDrafts,
  canPublish,
  editor: { save, publish, reload, requestReview, returnReview },
}: {
  organizationSlug: string;
  page: HandbookPageDraft;
  canManageDrafts: boolean;
  canPublish: boolean;
  editor: ReturnType<typeof useHandbookDraft>;
}) {
  const { t } = useTranslation('handbook');
  const publicationHintId = useId();
  const [importing, setImporting] = useState(false);
  const [assistantOpen, setAssistantOpen] = useState(false);
  const pending =
    save.isPending ||
    publish.isPending ||
    reload.isPending ||
    requestReview.isPending ||
    returnReview.isPending;
  const blocked = pending || importing;
  const conflict = isConflict(save.error) || isConflict(publish.error);
  const form = useForm({
    defaultValues: formValues(page),
    onSubmit: async ({ value }) => {
      if (!canManageDrafts || blocked || conflict) return;
      try {
        const saved = await save.mutateAsync({
          title: value.title.trim(),
          section: value.section.trim(),
          position: Number(value.position),
          markdown: value.markdown,
          expectedVersion: value.version,
        });
        publish.reset();
        form.reset(formValues(saved));
      } catch {
        // Keep the current form available when the write is refused.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const editorMarkdown = useSelector(form.store, (state) => state.values.markdown);
  const editorVersion = useSelector(form.store, (state) => state.values.version);
  const hasUnpublishedDraft = publicationState(page) !== 'published';
  const missingPublicationFields = (['title', 'section', 'markdown'] as const).filter(
    (field) => !page[field].trim(),
  );
  const showPublicationHint = hasUnpublishedDraft && missingPublicationFields.length > 0;
  useUnsavedChanges((canManageDrafts && dirty) || blocked);

  useLayoutEffect(() => {
    if (!dirty && !blocked && !conflict) form.reset(formValues(page));
  }, [page, form, dirty, blocked, conflict]);

  return (
    <Card>
      <CardContent>
        <form
          className="space-y-6"
          onSubmit={(event) => {
            event.preventDefault();
            if (dirty && !blocked && !conflict) void form.handleSubmit();
          }}
        >
          <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,2fr)_minmax(0,1fr)_minmax(10rem,14rem)]">
            <form.Field name="title">
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.title)}
                  maxLength={200}
                  disabled={!canManageDrafts || pending}
                />
              )}
            </form.Field>
            <form.Field name="section">
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.section)}
                  maxLength={100}
                  disabled={!canManageDrafts || pending}
                />
              )}
            </form.Field>
            <form.Field
              name="position"
              validators={{
                onSubmit: ({ value }) =>
                  /^\d+$/.test(value) && Number(value) <= 2_147_483_647
                    ? undefined
                    : t(($) => $.invalidPosition),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.position)}
                  description={canManageDrafts ? t(($) => $.positionHelp) : undefined}
                  type="number"
                  min="0"
                  max="2147483647"
                  step="1"
                  disabled={!canManageDrafts || pending}
                />
              )}
            </form.Field>
          </div>
          <form.Field name="markdown">
            {(field) => (
              <FormMarkdownField
                field={field}
                label={t(($) => $.markdown)}
                rows={14}
                maxLength={maxMarkdownLength}
                disabled={!canManageDrafts || pending || importing}
                actions={
                  canManageDrafts ? (
                    <>
                      <MarkdownFileInput
                        disabled={blocked}
                        onReadingChange={setImporting}
                        onImport={field.handleChange}
                      />
                      <Button
                        type="button"
                        variant="outline"
                        size="sm"
                        disabled={blocked || conflict}
                        onClick={() => setAssistantOpen(true)}
                      >
                        <SparklesIcon aria-hidden="true" />
                        {t(($) => $.draftWithAi)}
                      </Button>
                    </>
                  ) : undefined
                }
              />
            )}
          </form.Field>
          {conflict ? (
            <p role="alert" className="m-0 text-sm text-destructive">
              {t(($) => $.staleEdit)}
            </p>
          ) : (
            <ErrorMessage error={publish.error ?? save.error} />
          )}
          <ErrorMessage error={reload.error} />
          {showPublicationHint && (
            <div id={publicationHintId} role="status" className="text-sm text-muted-foreground">
              <p className="m-0">{t(($) => $.publicationMissingFields)}</p>
              <ul className="mb-0 mt-1 list-disc ps-5">
                {missingPublicationFields.map((field) => (
                  <li key={field}>{t(($) => $[field])}</li>
                ))}
              </ul>
            </div>
          )}
          <div className="flex flex-wrap items-center gap-3 border-t border-border pt-4">
            {canManageDrafts && (
              <Button type="submit" disabled={blocked || !dirty || conflict} variant="outline">
                <SaveIcon aria-hidden="true" />
                {t(($) => $.saveDraft)}
              </Button>
            )}
            {canPublish && (
              <Button
                type="button"
                aria-describedby={showPublicationHint ? publicationHintId : undefined}
                disabled={
                  blocked || dirty || conflict || !hasUnpublishedDraft || showPublicationHint
                }
                onClick={() =>
                  publish.mutate(
                    { expectedVersion: form.state.values.version },
                    {
                      onSuccess: (result) => {
                        save.reset();
                        form.reset(formValues(result));
                      },
                    },
                  )
                }
              >
                <SendIcon aria-hidden="true" />
                {t(($) => $.publishPage)}
              </Button>
            )}
            {conflict && (
              <Button
                type="button"
                disabled={blocked}
                variant="outline"
                onClick={() =>
                  reload.mutate(undefined, {
                    onSuccess: (result) => {
                      form.reset(formValues(result));
                      save.reset();
                      publish.reset();
                      requestReview.reset();
                      returnReview.reset();
                    },
                  })
                }
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $.reload)}
              </Button>
            )}
            {!dirty && !blocked && (save.isSuccess || publish.isSuccess) && (
              <SaveStatus
                state="saved"
                label={t(($) => $[publish.isSuccess ? 'pagePublished' : 'draftSaved'])}
              />
            )}
          </div>
        </form>
        <HandbookReviewControls
          organizationSlug={organizationSlug}
          page={page}
          canManageDrafts={canManageDrafts}
          canPublish={canPublish}
          disabled={blocked || dirty || conflict}
          requestReview={requestReview}
          returnReview={returnReview}
        />
        {canManageDrafts && (
          <HandbookDraftAssistant
            organizationSlug={organizationSlug}
            pageSlug={page.slug}
            open={assistantOpen}
            editorMarkdown={editorMarkdown}
            editorVersion={editorVersion}
            savedVersion={page.version}
            onClose={() => setAssistantOpen(false)}
            onApply={(markdown) => {
              form.setFieldValue('markdown', markdown);
              setAssistantOpen(false);
            }}
          />
        )}
      </CardContent>
    </Card>
  );
}

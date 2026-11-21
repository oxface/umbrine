import { useState } from 'react';
import type { ReviewAssistant } from './ReviewAssistant';
import { CheckCheckIcon, CopyIcon, SendIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { EditorStatus } from './EditorStatus';
import type { Objective } from './api';
import { reviewApi, type Review } from './api';

export function ClaimEditor({
  organizationSlug,
  userId,
  objective,
  review,
  busy,
  disabled,
  submitBlocked,
  terminal,
  onSubmit,
  onSaved,
  Assistant,
}: {
  organizationSlug: string;
  userId: string;
  objective: Objective;
  review: Review;
  busy: boolean;
  disabled: boolean;
  submitBlocked: boolean;
  terminal: boolean;
  onSubmit: (version: Review['claimDraft']['version']) => void;
  onSaved: () => Promise<unknown>;
  Assistant?: ReviewAssistant;
}) {
  const [applying, setApplying] = useState(false);
  const { t } = useTranslation('objectiveReviews');
  const editor = useRecordEditor({
    initial: review.claimDraft,
    editable: !busy && !disabled && !applying,
    queryKey: ['growth-claim-draft', userId, organizationSlug, objective.slug],
    historyKey: ['growth-own-review', userId, organizationSlug, objective.slug],
    valuesOf: (draft: Review['claimDraft']) => ({
      description: draft.description,
      progressKeys: draft.progressKeys,
    }),
    saveRecord: async (values, draft) =>
      (
        await reviewApi.saveDraft(organizationSlug, objective.slug, {
          ...values,
          expectedVersion: draft.version,
        })
      ).claimDraft,
    loadRecord: async () => (await reviewApi.mine(organizationSlug, objective.slug)).claimDraft,
    onSaved,
  });
  const progressKeys = editor.values.progressKeys;
  if (terminal && !editor.dirty && !editor.pending && !editor.save.error && !editor.reload.error)
    return null;
  return (
    <section
      aria-label={t(($) => $.currentDraft)}
      className="space-y-4 rounded-lg border border-border p-4"
    >
      <h3>{t(($) => $.currentDraft)}</h3>
      <p className="text-sm text-muted-foreground">{t(($) => $.draftHelp)}</p>
      {terminal && <p className="text-sm">{t(($) => $.unsubmittedDraftHelp)}</p>}
      <EditorStatus
        dirty={editor.dirty}
        pending={editor.pending}
        saveError={terminal ? null : editor.save.error}
        error={editor.reload.error ?? editor.save.error}
        retry={editor.retry}
        reload={() => editor.reload.mutate()}
      />
      <editor.form.Field name="description">
        {(field) => (
          <FormTextField
            field={field}
            rows={5}
            maxLength={16000}
            disabled={busy || disabled || applying}
            label={t(($) => $.description)}
          />
        )}
      </editor.form.Field>
      <Button
        variant="outline"
        disabled={busy || disabled || applying}
        onClick={() => {
          editor.form.setFieldValue(
            'description',
            editor.values.description || objective.completionDescription,
          );
          editor.form.setFieldValue(
            'progressKeys',
            objective.content.progress.map((entry) => entry.key),
          );
        }}
      >
        <CopyIcon aria-hidden="true" />
        {t(($) => $.seed)}
      </Button>
      <fieldset className="space-y-3">
        <legend className="mb-2 text-sm font-medium">{t(($) => $.includeProgress)}</legend>
        {!objective.content.progress.length && <p className="text-sm">{t(($) => $.noProgress)}</p>}
        {objective.content.progress.map((entry) => (
          <label key={entry.key} className="flex items-start gap-3 text-sm">
            <Checkbox
              className="mt-1"
              disabled={busy || disabled || applying}
              checked={progressKeys.includes(entry.key)}
              onCheckedChange={(checked) =>
                editor.form.setFieldValue(
                  'progressKeys',
                  checked
                    ? [...progressKeys, entry.key]
                    : progressKeys.filter((key) => key !== entry.key),
                )
              }
            />
            <span className="min-w-0 whitespace-pre-wrap wrap-break-word">
              {entry.recordedOn} · {entry.notes}
            </span>
          </label>
        ))}
      </fieldset>
      {!terminal && Assistant && (
        <Assistant
          organizationSlug={organizationSlug}
          userId={userId}
          objective={objective}
          scope={{ kind: 'own', purpose: 'Completion' }}
          sourceVersion={`${review.version}:${editor.record.version}`}
          disabled={
            busy ||
            disabled ||
            applying ||
            editor.dirty ||
            editor.pending ||
            !!editor.save.error ||
            !!editor.reload.error
          }
          onApplying={setApplying}
          onApplied={async () => {
            await editor.replaceFromSavedRecord(
              (await reviewApi.mine(organizationSlug, objective.slug)).claimDraft,
            );
            await onSaved();
          }}
        />
      )}
      {!terminal && (
        <Button
          disabled={
            busy ||
            applying ||
            disabled ||
            submitBlocked ||
            editor.dirty ||
            editor.pending ||
            !!editor.save.error ||
            !!editor.reload.error ||
            !editor.values.description.trim()
          }
          onClick={() => onSubmit(editor.record.version)}
        >
          {review.status === 'ClaimReturned' || review.status === 'ClaimPending' ? (
            <SendIcon aria-hidden="true" />
          ) : (
            <CheckCheckIcon aria-hidden="true" />
          )}
          {t(($) =>
            review.status === 'ClaimReturned' || review.status === 'ClaimPending'
              ? $.resubmit
              : $.submit,
          )}
        </Button>
      )}
    </section>
  );
}

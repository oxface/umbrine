import { useState } from 'react';
import { ObjectiveAssistant } from '../objective-assistance/ObjectiveAssistant';
import { roadmapApi } from './api';
import { ObjectiveWorkspace } from './ObjectiveWorkspace';
import { useTranslation } from '@umbrine/i18n';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { TextField } from '@umbrine/ui/components/text-field';
import { EditorStatus } from '@umbrine/growth-objective-work';
import type { Baseline, Objective } from './api';
import { useObjectiveEditor } from './useObjectiveEditor';
import { ObjectiveActions } from './ObjectiveActions';
export function ObjectiveEditor({
  organizationSlug,
  userId,
  initial,
  baselines,
  readOnly = false,
}: {
  organizationSlug: string;
  userId: string;
  initial: Objective;
  baselines: Baseline[];
  readOnly?: boolean;
}) {
  const { t } = useTranslation('roadmap');
  const [applying, setApplying] = useState(false);
  const workPaused = !!initial.pendingCancellationId;
  const editor = useObjectiveEditor(
    organizationSlug,
    userId,
    initial,
    readOnly || workPaused || applying,
  );
  const editable = editor.editable && !editor.reloading;
  const retainedDraft = editor.dirty || editor.pending || !!editor.error;
  return (
    <>
      {((!readOnly && !workPaused && initial.state !== 'cancelled') || retainedDraft) && (
        <EditorStatus
          dirty={editor.dirty}
          pending={editor.pending}
          saveError={readOnly ? null : editor.save.error}
          error={editor.error}
          retry={editor.retry}
          reload={editor.reload}
        />
      )}
      <ObjectiveWorkspace
        organizationSlug={organizationSlug}
        userId={userId}
        readOnly={readOnly}
        objective={{ ...editor.record, content: editor.content }}
        reviewActionsDisabled={
          applying || editor.dirty || editor.pending || !!editor.save.error || !!editor.error
        }
        editing={editable ? { baselines, onChange: editor.update } : undefined}
        progressActions={
          !readOnly &&
          !workPaused && (
            <ObjectiveActions
              organizationSlug={organizationSlug}
              userId={userId}
              record={editor.record}
              disabled={applying || editor.dirty || editor.pending || !!editor.save.error}
              onAction={(action) => editor.action.mutate(action)}
            />
          )
        }
        details={
          (readOnly || workPaused) && !retainedDraft ? undefined : (
            <div className="grid gap-5">
              {!readOnly && !workPaused && (
                <ObjectiveAssistant
                  organizationSlug={organizationSlug}
                  userId={userId}
                  objective={editor.record}
                  scope={{ kind: 'own', purpose: 'Objective' }}
                  disabled={
                    applying || editor.dirty || editor.pending || !!editor.error || !editor.editable
                  }
                  onApplying={setApplying}
                  onApplied={async () =>
                    editor.replaceFromSavedRecord(
                      await roadmapApi.objective(organizationSlug, initial.slug),
                    )
                  }
                />
              )}
              <editor.form.Field name="content.title">
                {(field) => (
                  <FormTextField
                    field={field}
                    label={t(($) => $.objectiveTitle)}
                    maxLength={200}
                    disabled={!editable}
                  />
                )}
              </editor.form.Field>
              <editor.form.Field name="content.activities">
                {(field) => (
                  <FormTextField
                    field={field}
                    label={t(($) => $.activities)}
                    rows={5}
                    disabled={!editable}
                  />
                )}
              </editor.form.Field>
              <editor.form.Field name="content.evidenceExpectations">
                {(field) => (
                  <FormTextField
                    field={field}
                    label={t(($) => $.expectations)}
                    rows={4}
                    disabled={!editable}
                  />
                )}
              </editor.form.Field>
              <TextField
                type="date"
                label={t(($) => $.dueOn)}
                value={editor.content.dueOn ?? ''}
                disabled={!editable}
                onChange={(dueOn) => editor.update({ ...editor.content, dueOn: dueOn || null })}
              />
            </div>
          )
        }
      />
    </>
  );
}

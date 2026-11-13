import { ObjectiveWorkspace } from './ObjectiveWorkspace';
import { useTranslation } from '@umbrine/i18n';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { TextField } from '@umbrine/ui/components/text-field';
import { EditorStatus } from '@/shared/EditorStatus';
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
  const editor = useObjectiveEditor(organizationSlug, userId, initial, readOnly);
  const editable = editor.editable && !editor.reloading;
  const retainedDraft = editor.dirty || editor.pending || !!editor.error;
  return (
    <>
      {(!readOnly || retainedDraft) && (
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
          editor.dirty || editor.pending || !!editor.save.error || !!editor.error
        }
        editing={editable ? { baselines, onChange: editor.update } : undefined}
        progressActions={
          !readOnly && (
            <ObjectiveActions
              organizationSlug={organizationSlug}
              userId={userId}
              record={editor.record}
              disabled={editor.dirty || editor.pending || !!editor.save.error}
              onAction={(action) => editor.action.mutate(action)}
            />
          )
        }
        details={
          readOnly && !retainedDraft ? undefined : (
            <div className="grid gap-5">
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

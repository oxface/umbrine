import { Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { TextField } from '@umbrine/ui/components/text-field';
import { Button } from '@umbrine/ui/components/button';
import { EditorStatus } from '@/shared/EditorStatus';
import type { Baseline, Objective } from './api';
import { useObjectiveEditor } from './useObjectiveEditor';
import { ObjectiveActions } from './ObjectiveActions';
import { ProgressEntries } from './ProgressEntries';
import { SkillMapping, SkillReference } from './SkillMapping';
import { RoadmapHistory } from './RoadmapHistory';
import { Tabs, TabsList, TabsTrigger, TabsContent } from '@umbrine/ui/components/tabs';
export function ObjectiveEditor({
  organizationSlug,
  userId,
  initial,
  baselines,
}: {
  organizationSlug: string;
  userId: string;
  initial: Objective;
  baselines: Baseline[];
}) {
  const { t } = useTranslation('roadmap');
  const editor = useObjectiveEditor(organizationSlug, userId, initial);
  const editable = editor.editable && !editor.reloading;
  return (
    <>
      <EditorStatus
        dirty={editor.dirty}
        pending={editor.pending}
        saveError={editor.save.error}
        error={editor.error}
        retry={editor.retry}
        reload={editor.reload}
      />
      <Tabs defaultValue="details" className="min-w-0 gap-5">
        <div className="min-w-0 overflow-x-auto">
          <TabsList variant="line" className="h-11 min-w-full justify-start">
            <TabsTrigger value="details">{t(($) => $.objectiveDetails)}</TabsTrigger>
            <TabsTrigger value="requirements">{t(($) => $.requirementsTab)}</TabsTrigger>
            <TabsTrigger value="progress">{t(($) => $.progressTab)}</TabsTrigger>
            <TabsTrigger value="history">{t(($) => $.historyTab)}</TabsTrigger>
          </TabsList>
        </div>
        <TabsContent value="details" keepMounted>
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
        </TabsContent>
        <TabsContent value="requirements" keepMounted>
          <section className="space-y-3">
            <h2>{t(($) => $.requirements)}</h2>
            {!editor.content.requirements.length && (
              <p className="text-sm">{t(($) => $.noRequirements)}</p>
            )}
            {editor.content.requirements.map((requirement, index) => (
              <div
                key={`${requirement.skillSlug}:${requirement.revision}:${requirement.levelKey}:${requirement.pointKey}`}
                className="space-y-2"
              >
                <SkillReference organizationSlug={organizationSlug} requirement={requirement} />
                {editable && (
                  <Button
                    variant="outline"
                    onClick={() =>
                      editor.update({
                        ...editor.content,
                        requirements: editor.content.requirements.filter(
                          (_, position) => position !== index,
                        ),
                      })
                    }
                  >
                    <Trash2Icon aria-hidden="true" />
                    {t(($) => $.removeRequirement)}
                  </Button>
                )}
              </div>
            ))}
            {editable && editor.content.requirements.length < 100 && (
              <SkillMapping
                organizationSlug={organizationSlug}
                points
                baselines={baselines}
                existing={editor.content.requirements}
                actionLabel={t(($) => $.linkRequirement)}
                onSelect={(requirement) =>
                  editor.update({
                    ...editor.content,
                    requirements: [...editor.content.requirements, requirement],
                  })
                }
              />
            )}
          </section>
        </TabsContent>
        <TabsContent value="progress" keepMounted>
          <ProgressEntries
            entries={editor.content.progress}
            editable={editable}
            onChange={(progress) => editor.update({ ...editor.content, progress })}
          />
        </TabsContent>
        <TabsContent value="history" keepMounted>
          <RoadmapHistory
            organizationSlug={organizationSlug}
            userId={userId}
            objectiveSlug={initial.slug}
          />
        </TabsContent>
      </Tabs>
      <ObjectiveActions
        record={editor.record}
        disabled={editor.dirty || editor.pending || !!editor.save.error}
        onAction={(action) => editor.action.mutate(action)}
      />
    </>
  );
}

import { PlanningAssistant } from '../planning-assistance/PlanningAssistant';
import { useQueryClient } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { RoadmapHeading } from './RoadmapHeading';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { TextField } from '@umbrine/ui/components/text-field';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { EditorStatus } from '@umbrine/growth-objective-work';
import { MyParticipants } from '../mentoring/MyParticipants';
import { RoadmapWorkspace } from './RoadmapWorkspace';
import { CloseRoadmap } from './CloseRoadmap';
import { roadmapApi, type Plan, type Workspace } from './api';

export function PlanEditor({
  sections,
  organizationSlug,
  userId,
  initial,
  objectiveSlug,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  userId: string;
  initial: Plan;
  objectiveSlug?: string;
}) {
  const { t } = useTranslation('roadmap');
  const client = useQueryClient();
  const active = initial.state === 'active';
  const editor = useRecordEditor({
    initial,
    editable: active,
    queryKey: ['growth-roadmap-plan', userId, organizationSlug, initial.id],
    historyKey: ['growth-roadmap-history', userId, organizationSlug, initial.id],
    valuesOf: (record: Plan) => ({ content: record.content, title: record.title }),
    saveRecord: (values, record) =>
      roadmapApi.save(organizationSlug, record.id, values.content, values.title, record.version),
    loadRecord: async () => {
      const workspace = await roadmapApi.workspace(organizationSlug, initial.id);
      if (!workspace.roadmap) throw new Error(t(($) => $.unavailable));
      return workspace.roadmap;
    },
    onSaved: async (record) => {
      client.setQueryData<Workspace>(
        ['growth-roadmap-workspace', userId, organizationSlug, initial.id],
        (previous) =>
          previous &&
          (!previous.roadmap || BigInt(previous.roadmap.version) <= BigInt(record.version))
            ? { ...previous, roadmap: record }
            : previous,
      );
      await client.invalidateQueries({ queryKey: ['growth-roadmaps', userId, organizationSlug] });
    },
  });
  const content = editor.values.content;
  const retainedDraft =
    editor.dirty || editor.pending || !!editor.save.error || !!editor.reload.error;
  return (
    <>
      <RoadmapHeading title={editor.values.title} state={initial.state}>
        {active && (
          <CloseRoadmap
            organizationSlug={organizationSlug}
            userId={userId}
            roadmap={editor.record}
            disabled={
              editor.dirty || editor.pending || !!editor.save.error || !!editor.reload.error
            }
          />
        )}
      </RoadmapHeading>
      {(active || retainedDraft) && (
        <EditorStatus
          dirty={editor.dirty}
          pending={editor.pending}
          error={editor.save.error ?? editor.reload.error}
          saveError={active ? editor.save.error : null}
          retry={editor.retry}
          reload={() => editor.reload.mutate()}
        />
      )}
      <RoadmapWorkspace
        organizationSlug={organizationSlug}
        userId={userId}
        content={content}
        roadmapId={initial.id}
        readOnly={!active}
        sections={sections}
        objectiveSlug={objectiveSlug}
        participants={<MyParticipants organizationSlug={organizationSlug} />}
        editing={
          active || retainedDraft
            ? {
                disabled: !active || editor.reload.isPending,
                onTargetChange: (targetProfile) =>
                  editor.form.setFieldValue('content.targetProfile', targetProfile),
                onBaselinesChange: (entries) =>
                  editor.form.setFieldValue('content.baselines', entries),
                baselineAssistance: (
                  <PlanningAssistant
                    organizationSlug={organizationSlug}
                    userId={userId}
                    target={{ kind: 'Baseline', roadmapId: initial.id, skillSlug: null }}
                    version={editor.record.version}
                    selectedRequirements={[]}
                    disabled={
                      editor.dirty || editor.pending || !!editor.save.error || !!editor.reload.error
                    }
                    onApplied={async (result) => {
                      if (result.roadmap) await editor.replaceFromSavedRecord(result.roadmap);
                    }}
                  />
                ),
                objectivePlanning: (requirements) => (
                  <PlanningAssistant
                    organizationSlug={organizationSlug}
                    userId={userId}
                    target={{ kind: 'Objectives', roadmapId: initial.id, skillSlug: null }}
                    version={editor.record.version}
                    selectedRequirements={requirements}
                    disabled={
                      editor.dirty || editor.pending || !!editor.save.error || !!editor.reload.error
                    }
                    onApplied={async () => {
                      await client.invalidateQueries({
                        queryKey: ['growth-objectives', userId, organizationSlug, initial.id],
                      });
                    }}
                  />
                ),
                plan: (
                  <fieldset disabled={!active || editor.reload.isPending} className="min-w-0">
                    <Card>
                      <CardContent className="grid gap-5 p-4 sm:p-6">
                        <editor.form.Field name="title">
                          {(field) => (
                            <FormTextField
                              field={field}
                              label={t(($) => $.roadmapName)}
                              maxLength={200}
                            />
                          )}
                        </editor.form.Field>
                        <p className="text-sm">{t(($) => $.datesHelp)}</p>
                        <TextField
                          type="date"
                          label={t(($) => $.startsOn)}
                          value={content.startsOn ?? ''}
                          onChange={(value) =>
                            editor.form.setFieldValue('content.startsOn', value || null)
                          }
                        />
                        <TextField
                          type="date"
                          label={t(($) => $.endsOn)}
                          value={content.endsOn ?? ''}
                          onChange={(value) =>
                            editor.form.setFieldValue('content.endsOn', value || null)
                          }
                        />
                        <TextField
                          type="date"
                          label={t(($) => $.nextReview)}
                          value={content.nextReviewOn ?? ''}
                          onChange={(value) =>
                            editor.form.setFieldValue('content.nextReviewOn', value || null)
                          }
                        />
                        <editor.form.Field name="content.notes">
                          {(field) => (
                            <FormTextField field={field} label={t(($) => $.notes)} rows={5} />
                          )}
                        </editor.form.Field>
                      </CardContent>
                    </Card>
                  </fieldset>
                ),
              }
            : undefined
        }
      />
    </>
  );
}

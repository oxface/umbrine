import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { TextField } from '@umbrine/ui/components/text-field';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { EditorStatus } from '@/shared/EditorStatus';
import { roadmapApi, type Plan, type Workspace } from './api';
import { useRoadmapAccess } from './useRoadmapAccess';
import { Baselines } from './Baselines';
import { TargetProfile } from './TargetProfile';
import { RoadmapObjectives } from './RoadmapObjectives';
import { RoadmapHistory } from './RoadmapHistory';
import { Tabs, TabsList, TabsTrigger, TabsContent } from '@umbrine/ui/components/tabs';
export function RoadmapView({
  organizationSlug,
  objectiveSlug,
}: {
  organizationSlug: string;
  objectiveSlug?: string;
}) {
  const { t } = useTranslation('roadmap');
  const access = useRoadmapAccess(organizationSlug);
  const client = useQueryClient();
  const queryKey = ['growth-roadmap-workspace', access.userId, organizationSlug];
  const query = useQuery({
    queryKey,
    queryFn: () => roadmapApi.workspace(organizationSlug),
    enabled: access.allowed,
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    mutationFn: () => roadmapApi.create(organizationSlug),
    onSuccess: () => client.invalidateQueries({ queryKey }),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-6">
      <h1>{t(($) => $.title)}</h1>
      <p>{t(($) => $.intro)}</p>
      <ErrorMessage error={access.query.error ?? query.error ?? create.error} />
      {!access.query.isPending && !access.query.error && !access.allowed && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {access.allowed && query.isPending && <p role="status">{t(($) => $.loading)}</p>}
      {access.allowed && (query.error || create.error) && (
        <Button
          variant="outline"
          onClick={() => {
            create.reset();
            void query.refetch();
          }}
        >
          {t(($) => $.refresh)}
        </Button>
      )}
      {access.allowed && query.data && (
        <>
          <p>{t(($) => $.person, { name: query.data.displayName })}</p>
          {query.data.roadmap ? (
            <>
              <PlanEditor
                key={`${access.userId}:${organizationSlug}:${query.data.roadmap.id}`}
                organizationSlug={organizationSlug}
                userId={access.userId}
                objectiveSlug={objectiveSlug}
                initial={query.data.roadmap}
              />
            </>
          ) : (
            <Button disabled={create.isPending} onClick={() => create.mutate()}>
              {t(($) => $.create)}
            </Button>
          )}
        </>
      )}
    </div>
  );
}
function PlanEditor({
  organizationSlug,
  userId,
  initial,
  objectiveSlug,
}: {
  organizationSlug: string;
  userId: string;
  initial: Plan;
  objectiveSlug?: string;
}) {
  const { t } = useTranslation('roadmap');
  const client = useQueryClient();
  const editor = useRecordEditor({
    initial,
    editable: true,
    queryKey: ['growth-roadmap-plan', userId, organizationSlug],
    historyKey: ['growth-roadmap-history', userId, organizationSlug],
    valuesOf: (record: Plan) => ({ content: record.content }),
    saveRecord: (values, record) =>
      roadmapApi.save(organizationSlug, values.content, record.version),
    loadRecord: async () => {
      const workspace = await roadmapApi.workspace(organizationSlug);
      if (!workspace.roadmap) throw new Error(t(($) => $.unavailable));
      return workspace.roadmap;
    },
    onSaved: async (record) => {
      client.setQueryData<Workspace>(
        ['growth-roadmap-workspace', userId, organizationSlug],
        (previous) => (previous ? { ...previous, roadmap: record } : previous),
      );
    },
  });
  const content = editor.values.content;
  return (
    <Tabs defaultValue={objectiveSlug ? 'objectives' : 'overview'} className="space-y-5">
      <div className="overflow-x-auto pb-1">
        <TabsList aria-label={t(($) => $.title)}>
          <TabsTrigger value="overview">{t(($) => $.overviewTab)}</TabsTrigger>
          <TabsTrigger value="objectives">{t(($) => $.objectives)}</TabsTrigger>
          <TabsTrigger value="baseline">{t(($) => $.baselineTab)}</TabsTrigger>
          <TabsTrigger value="plan">{t(($) => $.planTab)}</TabsTrigger>
          <TabsTrigger value="history">{t(($) => $.historyTab)}</TabsTrigger>
        </TabsList>
      </div>
      <EditorStatus
        dirty={editor.dirty}
        pending={editor.pending}
        error={editor.save.error ?? editor.reload.error}
        saveError={editor.save.error}
        retry={editor.retry}
        reload={() => editor.reload.mutate()}
      />
      <TabsContent keepMounted value="overview">
        <fieldset disabled={editor.reload.isPending} className="min-w-0 space-y-6">
          <TargetProfile
            organizationSlug={organizationSlug}
            baselines={content.baselines}
            target={content.targetProfile}
            onChange={(targetProfile) =>
              editor.form.setFieldValue('content.targetProfile', targetProfile)
            }
          />
        </fieldset>
      </TabsContent>
      <TabsContent keepMounted value="objectives">
        <RoadmapObjectives
          baselines={content.baselines}
          organizationSlug={organizationSlug}
          userId={userId}
          objectiveSlug={objectiveSlug}
        />
      </TabsContent>
      <TabsContent keepMounted value="plan">
        <fieldset disabled={editor.reload.isPending} className="min-w-0">
          <Card>
            <CardContent className="grid gap-5 p-4 sm:p-6">
              <p className="text-sm">{t(($) => $.datesHelp)}</p>
              <TextField
                type="date"
                label={t(($) => $.startsOn)}
                value={content.startsOn ?? ''}
                onChange={(value) => editor.form.setFieldValue('content.startsOn', value || null)}
              />
              <TextField
                type="date"
                label={t(($) => $.endsOn)}
                value={content.endsOn ?? ''}
                onChange={(value) => editor.form.setFieldValue('content.endsOn', value || null)}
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
                {(field) => <FormTextField field={field} label={t(($) => $.notes)} rows={5} />}
              </editor.form.Field>
            </CardContent>
          </Card>
        </fieldset>
      </TabsContent>
      <TabsContent keepMounted value="baseline">
        <fieldset disabled={editor.reload.isPending} className="min-w-0">
          <Baselines
            organizationSlug={organizationSlug}
            entries={content.baselines}
            onChange={(entries) => editor.form.setFieldValue('content.baselines', entries)}
          />
        </fieldset>
      </TabsContent>
      <TabsContent keepMounted value="history">
        <RoadmapHistory organizationSlug={organizationSlug} userId={userId} />
      </TabsContent>
    </Tabs>
  );
}

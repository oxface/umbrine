import { RefreshCwIcon, PlusIcon } from 'lucide-react';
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
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { QueryContent } from '@umbrine/ui/components/query-content';
export function RoadmapView({
  sections,
  organizationSlug,
  objectiveSlug,
}: {
  sections?: RecordSectionControl;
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
      <ErrorMessage error={access.query.error ?? create.error} />
      {!access.query.isPending && !access.query.error && !access.allowed && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {access.allowed && (query.error || create.error) && (
        <Button
          variant="outline"
          onClick={() => {
            create.reset();
            void query.refetch();
          }}
        >
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $.refresh)}
        </Button>
      )}
      {access.allowed && (
        <QueryContent state={query} loading={t(($) => $.loading)}>
          {(data) => (
            <>
              <p>{t(($) => $.person, { name: data.displayName })}</p>
              {data.roadmap ? (
                <>
                  <PlanEditor
                    sections={sections}
                    key={`${access.userId}:${organizationSlug}:${data.roadmap.id}`}
                    organizationSlug={organizationSlug}
                    userId={access.userId}
                    objectiveSlug={objectiveSlug}
                    initial={data.roadmap}
                  />
                </>
              ) : (
                <Button disabled={create.isPending} onClick={() => create.mutate()}>
                  <PlusIcon aria-hidden="true" />
                  {t(($) => $.create)}
                </Button>
              )}
            </>
          )}
        </QueryContent>
      )}
    </div>
  );
}
function PlanEditor({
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
    <>
      <EditorStatus
        dirty={editor.dirty}
        pending={editor.pending}
        error={editor.save.error ?? editor.reload.error}
        saveError={editor.save.error}
        retry={editor.retry}
        reload={() => editor.reload.mutate()}
      />
      <RecordTabs
        {...sections}
        defaultValue={objectiveSlug ? 'objectives' : 'overview'}
        label={t(($) => $.title)}
        keepMounted
        items={[
          {
            value: 'overview',
            label: t(($) => $.overviewTab),
            content: (
              <>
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
              </>
            ),
          },
          {
            value: 'objectives',
            label: t(($) => $.objectives),
            content: (
              <>
                <RoadmapObjectives
                  baselines={content.baselines}
                  organizationSlug={organizationSlug}
                  userId={userId}
                  objectiveSlug={objectiveSlug}
                />
              </>
            ),
          },
          {
            value: 'plan',
            label: t(($) => $.planTab),
            content: (
              <>
                <fieldset disabled={editor.reload.isPending} className="min-w-0">
                  <Card>
                    <CardContent className="grid gap-5 p-4 sm:p-6">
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
              </>
            ),
          },
          {
            value: 'baseline',
            label: t(($) => $.baselineTab),
            count: content.baselines.length,
            content: (
              <>
                <fieldset disabled={editor.reload.isPending} className="min-w-0">
                  <Baselines
                    organizationSlug={organizationSlug}
                    entries={content.baselines}
                    onChange={(entries) => editor.form.setFieldValue('content.baselines', entries)}
                  />
                </fieldset>
              </>
            ),
          },
          {
            value: 'history',
            label: t(($) => $.historyTab),
            content: (
              <>
                <RoadmapHistory organizationSlug={organizationSlug} userId={userId} />
              </>
            ),
          },
        ]}
      />
    </>
  );
}

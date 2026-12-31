import { PlanningAssistant } from '../planning-assistance/PlanningAssistant';
import { ContextHelp } from '@umbrine/app-shell/help';
import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from 'lucide-react';
import { ActionsMenu } from '@umbrine/ui/components/actions-menu';
import { DropdownMenuItem } from '@umbrine/ui/components/dropdown-menu';
import { EditorStatus } from '@umbrine/growth-objective-work';
import { useState } from 'react';
import { Link, Navigate } from '@tanstack/react-router';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { api, type Skill } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
import { useSkillEditor } from './useSkillEditor';
import { SkillDefinition } from './SkillDefinition';
import { SkillRubric } from './SkillRubric';
import { FrameworkActions } from './FrameworkActions';
import { FrameworkHistory } from './FrameworkHistory';
import { FrameworkRevisions } from './FrameworkRevisions';
import { SkillLifecycleDialog } from './SkillLifecycleDialog';
export function SkillView({
  sections,
  organizationSlug,
  skillSlug,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  skillSlug: string;
}) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['growth-skill', permissions.userId, organizationSlug, skillSlug],
    queryFn: () => api.skill(organizationSlug, skillSlug),
    enabled: permissions.view,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/skills"
        params={{ organizationSlug }}
        className="text-sm text-muted-foreground hover:text-foreground"
      >
        ← {t(($) => $.skills)}
      </Link>
      <ErrorMessage error={permissions.query.error} />
      {!permissions.query.isPending && !permissions.view && !permissions.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {permissions.view && (
        <QueryContent state={query} loading={t(($) => $.loading)}>
          {(record) => (
            <SkillRecord
              sections={sections}
              key={`${permissions.userId}:${organizationSlug}:${skillSlug}`}
              organizationSlug={organizationSlug}
              userId={permissions.userId}
              initial={record}
              maintain={permissions.maintain}
            />
          )}
        </QueryContent>
      )}
    </div>
  );
}
function SkillRecord({
  sections,
  organizationSlug,
  userId,
  initial,
  maintain,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  userId: string;
  initial: Skill;
  maintain: boolean;
}) {
  const { t } = useTranslation('growth');
  const editor = useSkillEditor(organizationSlug, initial, maintain, userId);
  const client = useQueryClient();
  const [deleted, setDeleted] = useState(false);
  const [removing, setRemoving] = useState(false);
  const record = editor.record;
  if (deleted)
    return <Navigate to="/organizations/$organizationSlug/skills" params={{ organizationSlug }} />;

  return (
    <div className="grid min-w-0 gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1 className="mb-2 wrap-break-word">{editor.content.name || t(($) => $.untitled)}</h1>
            <ContextHelp label={t(($) => $.skills)} article="growth/framework" section="skills" />
          </div>
          <p className="m-0 text-sm">
            {record.isArchived
              ? t(($) => $.archived)
              : record.draft
                ? t(($) => $.revision, { number: record.draft.number })
                : t(($) => $.revision, { number: record.published?.number ?? 0 })}
          </p>
        </div>
        <div className="flex flex-wrap gap-3">
          {maintain && record.draft && !record.isArchived && (
            <PlanningAssistant
              organizationSlug={organizationSlug}
              userId={userId}
              target={{ kind: 'Skill', roadmapId: null, skillSlug: record.slug }}
              version={record.version}
              selectedRequirements={[]}
              disabled={editor.dirty || editor.pending || !!editor.error}
              onApplied={async (result) => {
                if (result.skill) await editor.replaceFromSavedRecord(result.skill);
              }}
            />
          )}
          <FrameworkActions
            maintain={maintain && !record.isArchived}
            hasDraft={record.draft !== null}
            dirty={editor.dirty}
            pending={editor.pending}
            error={editor.error}
            publish={() => editor.publish.mutate()}
            revise={() => editor.revise.mutate()}
          />
          {maintain && (
            <ActionsMenu
              recordName={editor.content.name || t(($) => $.untitled)}
              disabled={editor.dirty || editor.pending || !!editor.error}
            >
              <DropdownMenuItem
                variant={record.isArchived ? 'default' : 'destructive'}
                onClick={() => setRemoving(true)}
              >
                {record.isArchived ? (
                  <RotateCcwIcon aria-hidden="true" />
                ) : record.published ? (
                  <ArchiveIcon aria-hidden="true" />
                ) : (
                  <Trash2Icon aria-hidden="true" />
                )}
                {t(($) =>
                  record.isArchived
                    ? $.restoreSkill
                    : record.published
                      ? $.archiveSkill
                      : $.deleteSkill,
                )}
              </DropdownMenuItem>
            </ActionsMenu>
          )}
        </div>
      </div>
      {(record.isArchived || !record.draft) && (
        <p className="rounded-lg bg-muted p-4 text-sm">
          {t(($) => (record.isArchived ? $.archivedHelp : $.publishedHelp))}
        </p>
      )}
      <EditorStatus
        showStatus={record.draft !== null}
        dirty={editor.dirty}
        pending={editor.pending}
        error={editor.error}
        saveError={editor.save.error}
        retry={editor.retry}
        reload={() => editor.reload.mutate()}
      />
      <RecordTabs
        {...sections}
        keepMounted
        label={t(($) => $.skills)}
        items={[
          {
            value: 'definition',
            label: t(($) => $.editor),
            content: (
              <SkillDefinition
                editor={editor}
                maintain={maintain}
                tagAssistance={
                  maintain &&
                  !record.isArchived && (
                    <PlanningAssistant
                      organizationSlug={organizationSlug}
                      userId={userId}
                      target={{ kind: 'SkillTags', roadmapId: null, skillSlug: record.slug }}
                      version={record.version}
                      selectedRequirements={[]}
                      disabled={
                        editor.dirty ||
                        editor.pending ||
                        !!editor.error ||
                        !editor.tags.data?.some((tag) => !editor.selectedTags.includes(tag.id))
                      }
                      onApplied={async (result) => {
                        if (result.skill) await editor.acknowledgeSavedRecord(result.skill);
                      }}
                    />
                  )
                }
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $.history),
            content: (
              <FrameworkHistory
                queryKey={['growth-skill-history', userId, organizationSlug, record.slug]}
                load={(page, size) => api.skillHistory(organizationSlug, record.slug, page, size)}
                loadEntry={(entryId) =>
                  api.skillHistoryEntry(organizationSlug, record.slug, entryId)
                }
              />
            ),
          },
          {
            value: 'revisions',
            label: t(($) => $.revisions),
            content: (
              <FrameworkRevisions
                revisions={record.publishedRevisions}
                queryKey={['growth-skill-revision', userId, organizationSlug, record.slug]}
                load={(number) => api.skillRevision(organizationSlug, record.slug, number)}
                render={(revision) => (
                  <SkillRubric
                    levels={revision.content.levels}
                    editable={false}
                    update={() => {}}
                  />
                )}
              />
            ),
          },
        ]}
      />
      {removing && (
        <SkillLifecycleDialog
          organizationSlug={organizationSlug}
          record={{
            slug: record.slug,
            name: editor.content.name,
            version: record.version,
            publishedRevision: record.published?.number ?? null,
            isArchived: record.isArchived,
          }}
          onClose={() => setRemoving(false)}
          onChanged={async () => {
            await client.invalidateQueries({
              queryKey: ['growth-skills', userId, organizationSlug],
            });
            if (!record.published) setDeleted(true);
            else
              await editor.replaceFromSavedRecord(await api.skill(organizationSlug, record.slug));
          }}
        />
      )}
    </div>
  );
}

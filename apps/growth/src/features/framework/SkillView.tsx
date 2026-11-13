import { useState } from 'react';
import { Link, Navigate } from '@tanstack/react-router';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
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
  organizationSlug,
  skillSlug,
}: {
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
  organizationSlug,
  userId,
  initial,
  maintain,
}: {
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
          <h1 className="mb-2 wrap-break-word">{editor.content.name || t(($) => $.untitled)}</h1>
          <p className="m-0 text-sm">
            {record.isArchived
              ? t(($) => $.archived)
              : record.draft
                ? t(($) => $.revision, { number: record.draft.number })
                : t(($) => $.revision, { number: record.published?.number ?? 0 })}
          </p>
        </div>
        <div className="flex flex-wrap gap-3">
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
            <Button
              variant="outline"
              disabled={editor.dirty || editor.pending || !!editor.error}
              onClick={() => setRemoving(true)}
            >
              {t(($) =>
                record.isArchived
                  ? $.restoreSkill
                  : record.published
                    ? $.archiveSkill
                    : $.deleteSkill,
              )}
            </Button>
          )}
        </div>
      </div>
      {(record.isArchived || !record.draft) && (
        <p className="rounded-lg bg-muted p-4 text-sm">
          {t(($) => (record.isArchived ? $.archivedHelp : $.publishedHelp))}
        </p>
      )}
      <RecordTabs
        keepMounted
        label={t(($) => $.skills)}
        items={[
          {
            value: 'definition',
            label: t(($) => $.editor),
            content: <SkillDefinition editor={editor} maintain={maintain} />,
          },
          {
            value: 'history',
            label: t(($) => $.history),
            content: (
              <FrameworkHistory
                organizationSlug={organizationSlug}
                queryKey={['growth-skill-history', userId, organizationSlug, record.slug]}
                load={(page, size) => api.skillHistory(organizationSlug, record.slug, page, size)}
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
                render={(content) => (
                  <SkillRubric levels={content.levels} editable={false} update={() => {}} />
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

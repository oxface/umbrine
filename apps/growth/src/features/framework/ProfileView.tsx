import { PlanningAssistant } from '../planning-assistance/PlanningAssistant';
import { ContextHelp } from '@umbrine/app-shell/help';
import { EditorStatus } from '@umbrine/growth-objective-work';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { api, type Profile } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
import { useProfileEditor } from './useProfileEditor';
import { ProfileDefinition } from './ProfileDefinition';
import { FrameworkActions } from './FrameworkActions';
import { FrameworkHistory } from './FrameworkHistory';
import { FrameworkRevisions } from './FrameworkRevisions';
import { RequirementLabel } from './ProfileRequirementPicker';
export function ProfileView({
  sections,
  organizationSlug,
  profileSlug,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  profileSlug: string;
}) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['growth-profile', permissions.userId, organizationSlug, profileSlug],
    queryFn: () => api.profile(organizationSlug, profileSlug),
    enabled: permissions.view,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/target-profiles"
        params={{ organizationSlug }}
        className="text-sm text-muted-foreground hover:text-foreground"
      >
        ← {t(($) => $.profiles)}
      </Link>
      <ErrorMessage error={permissions.query.error} />
      {!permissions.query.isPending && !permissions.view && !permissions.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {permissions.view && (
        <QueryContent state={query} loading={t(($) => $.loading)}>
          {(record) => (
            <ProfileRecord
              sections={sections}
              key={`${permissions.userId}:${organizationSlug}:${profileSlug}`}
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
function ProfileRecord({
  sections,
  organizationSlug,
  userId,
  initial,
  maintain,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  userId: string;
  initial: Profile;
  maintain: boolean;
}) {
  const { t } = useTranslation('growth');
  const editor = useProfileEditor(organizationSlug, initial, maintain, userId);
  const record = editor.record;
  return (
    <div className="grid min-w-0 gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1 className="mb-2 wrap-break-word">{editor.content.name || t(($) => $.untitled)}</h1>
            <ContextHelp
              label={t(($) => $.profiles)}
              article="growth/framework"
              section="profiles"
            />
          </div>
          <p className="m-0 text-sm">
            {t(($) => $.revision, {
              number: record.draft?.number ?? record.published?.number ?? 0,
            })}
          </p>
        </div>
        <div className="flex flex-wrap gap-3">
          {maintain && record.draft && (
            <PlanningAssistant
              organizationSlug={organizationSlug}
              userId={userId}
              target={{
                kind: 'JobProfile',
                roadmapId: null,
                skillSlug: null,
                profileSlug: record.slug,
              }}
              version={record.version}
              selectedRequirements={[]}
              disabled={editor.dirty || editor.pending || !!editor.error}
              onApplied={async (result) => {
                if (result.profile) await editor.replaceFromSavedRecord(result.profile);
              }}
            />
          )}
          <FrameworkActions
            maintain={maintain}
            hasDraft={record.draft !== null}
            dirty={editor.dirty}
            pending={editor.pending}
            error={editor.error}
            publish={() => editor.publish.mutate()}
            revise={() => editor.revise.mutate()}
          />
        </div>
      </div>
      {!record.draft && (
        <p className="rounded-lg bg-muted p-4 text-sm">{t(($) => $.publishedHelp)}</p>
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
        label={t(($) => $.profiles)}
        items={[
          {
            value: 'definition',
            label: t(($) => $.editor),
            content: <ProfileDefinition organizationSlug={organizationSlug} editor={editor} />,
          },
          {
            value: 'history',
            label: t(($) => $.history),
            content: (
              <FrameworkHistory
                organizationSlug={organizationSlug}
                queryKey={['growth-profile-history', userId, organizationSlug, record.slug]}
                load={(page, size) => api.profileHistory(organizationSlug, record.slug, page, size)}
                loadEntry={(entryId) =>
                  api.profileHistoryEntry(organizationSlug, record.slug, entryId)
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
                queryKey={['growth-profile-revision', userId, organizationSlug, record.slug]}
                load={(number) => api.profileRevision(organizationSlug, record.slug, number)}
                render={(content) => (
                  <section className="grid gap-4">
                    <h3 className="m-0 text-sm font-semibold">{t(($) => $.requirements)}</h3>
                    {content.requirements.map((requirement) => (
                      <RequirementLabel
                        key={requirement.skillSlug}
                        organizationSlug={organizationSlug}
                        requirement={requirement}
                      />
                    ))}
                  </section>
                )}
              />
            ),
          },
        ]}
      />
    </div>
  );
}

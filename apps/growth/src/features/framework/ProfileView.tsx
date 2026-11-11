import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { TextField } from '@umbrine/ui/components/text-field';
import { api, type Profile } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
import { useProfileEditor } from './useProfileEditor';
import { ProfileRequirementPicker, RequirementLabel } from './ProfileRequirementPicker';
import { FrameworkActions } from './FrameworkActions';
import { FrameworkHistory } from './FrameworkHistory';
import { RevisionSelector } from './RevisionSelector';
export function ProfileView({
  organizationSlug,
  profileSlug,
}: {
  organizationSlug: string;
  profileSlug: string;
}) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const [revision, setRevision] = useState<number>();
  const query = useQuery({
    queryKey: ['growth-profile', permissions.userId, organizationSlug, profileSlug],
    queryFn: () => api.profile(organizationSlug, profileSlug),
    enabled: permissions.view,
    meta: { errorDisplay: 'inline' },
  });
  const selected = useQuery({
    queryKey: [
      'growth-profile-revision',
      permissions.userId,
      organizationSlug,
      profileSlug,
      revision,
    ],
    queryFn: () => api.profileRevision(organizationSlug, profileSlug, revision!),
    enabled: permissions.view && revision !== undefined,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-6">
      <ErrorMessage error={permissions.query.error ?? query.error ?? selected.error} />
      {!permissions.query.isPending && !permissions.view && !permissions.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {permissions.view && query.isPending && <p role="status">{t(($) => $.loading)}</p>}
      {permissions.view &&
        query.data &&
        (revision ? (
          <>
            <h1>{selected.data?.content.name ?? t(($) => $.profiles)}</h1>
            <RevisionSelector
              revisions={query.data.publishedRevisions}
              selected={revision}
              onChange={setRevision}
            />
            {selected.isPending && <p role="status">{t(($) => $.loading)}</p>}
            {selected.data && (
              <>
                <TextField
                  label={t(($) => $.description)}
                  rows={4}
                  value={selected.data.content.description}
                  onChange={() => {}}
                  disabled
                />
                <TextField
                  label={t(($) => $.source)}
                  rows={6}
                  value={selected.data.content.sourceText}
                  onChange={() => {}}
                  disabled
                />
                <section className="space-y-4">
                  <h2>{t(($) => $.requirements)}</h2>
                  {selected.data.content.requirements.map((requirement) => (
                    <RequirementLabel
                      key={requirement.skillSlug}
                      organizationSlug={organizationSlug}
                      requirement={requirement}
                    />
                  ))}
                </section>
              </>
            )}
          </>
        ) : (
          <ProfileEditor
            key={`${permissions.userId}:${organizationSlug}:${profileSlug}`}
            organizationSlug={organizationSlug}
            initial={query.data}
            userId={permissions.userId}
            maintain={permissions.maintain}
            onSelectRevision={setRevision}
          />
        ))}
    </div>
  );
}
function ProfileEditor({
  organizationSlug,
  initial,
  userId,
  maintain,
  onSelectRevision,
}: {
  organizationSlug: string;
  initial: Profile;
  userId: string;
  maintain: boolean;
  onSelectRevision: (revision?: number) => void;
}) {
  const { t } = useTranslation('growth');
  const editor = useProfileEditor(organizationSlug, initial, maintain, userId);
  return (
    <>
      <h1>{editor.content.name || t(($) => $.newProfile)}</h1>
      <FrameworkActions
        maintain={maintain}
        hasDraft={editor.record.draft !== null}
        dirty={editor.dirty}
        pending={editor.pending}
        saveError={editor.save.error}
        error={editor.error}
        publish={() => editor.publish.mutate()}
        revise={() => editor.revise.mutate()}
        retry={editor.retry}
        reload={() => editor.reload.mutate()}
      />
      <RevisionSelector
        revisions={editor.record.publishedRevisions}
        onChange={onSelectRevision}
        disabled={editor.dirty || editor.pending}
      />
      <Card>
        <CardContent className="grid gap-5 p-4 sm:p-6">
          <editor.form.Field name="content.name">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.name)}
                maxLength={200}
                disabled={!editor.editable}
              />
            )}
          </editor.form.Field>
          <editor.form.Field name="content.description">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.description)}
                maxLength={16000}
                rows={4}
                disabled={!editor.editable}
              />
            )}
          </editor.form.Field>
          <editor.form.Field name="content.sourceText">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.source)}
                description={t(($) => $.profileSourceHelp)}
                rows={7}
                disabled={!editor.editable}
              />
            )}
          </editor.form.Field>
        </CardContent>
      </Card>
      <section className="space-y-4">
        <h2>{t(($) => $.requirements)}</h2>
        {editor.content.requirements.map((requirement, index) => (
          <div
            className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-border p-4"
            key={requirement.skillSlug}
          >
            <RequirementLabel organizationSlug={organizationSlug} requirement={requirement} />
            {editor.editable && (
              <Button
                variant="ghost"
                onClick={() =>
                  editor.update({
                    ...editor.content,
                    requirements: editor.content.requirements.filter((_, i) => i !== index),
                  })
                }
              >
                {t(($) => $.removeRequirement)}
              </Button>
            )}
          </div>
        ))}
        {editor.editable && (
          <ProfileRequirementPicker
            organizationSlug={organizationSlug}
            requirements={editor.content.requirements}
            onAdd={(requirement) =>
              editor.update({
                ...editor.content,
                requirements: [...editor.content.requirements, requirement],
              })
            }
          />
        )}
      </section>
      <FrameworkHistory
        organizationSlug={organizationSlug}
        queryKey={['growth-profile-history', userId, organizationSlug, initial.slug]}
        load={(page, size) => api.profileHistory(organizationSlug, initial.slug, page, size)}
      />
    </>
  );
}

import { useState } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { TextField } from '@umbrine/ui/components/text-field';
import { api, type Skill } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
import { useSkillEditor } from './useSkillEditor';
import { SkillRubric } from './SkillRubric';
import { FrameworkActions } from './FrameworkActions';
import { FrameworkHistory } from './FrameworkHistory';
import { TagChoices } from './TagChoices';
import { RevisionSelector } from './RevisionSelector';
export function SkillView({
  organizationSlug,
  skillSlug,
}: {
  organizationSlug: string;
  skillSlug: string;
}) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const [revision, setRevision] = useState<number>();
  const query = useQuery({
    queryKey: ['growth-skill', permissions.userId, organizationSlug, skillSlug],
    queryFn: () => api.skill(organizationSlug, skillSlug),
    enabled: permissions.view,
    meta: { errorDisplay: 'inline' },
  });
  const selected = useQuery({
    queryKey: ['growth-skill-revision', permissions.userId, organizationSlug, skillSlug, revision],
    queryFn: () => api.skillRevision(organizationSlug, skillSlug, revision!),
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
            <h1>{selected.data?.content.name ?? t(($) => $.skills)}</h1>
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
                <SkillRubric
                  levels={selected.data.content.levels}
                  editable={false}
                  update={() => {}}
                />
              </>
            )}
          </>
        ) : (
          <SkillEditor
            key={`${permissions.userId}:${organizationSlug}:${skillSlug}`}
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
function SkillEditor({
  organizationSlug,
  initial,
  userId,
  maintain,
  onSelectRevision,
}: {
  organizationSlug: string;
  initial: Skill;
  userId: string;
  maintain: boolean;
  onSelectRevision: (revision?: number) => void;
}) {
  const { t } = useTranslation('growth');
  const editor = useSkillEditor(organizationSlug, initial, maintain, userId);
  const tags = useQuery({
    queryKey: ['growth-tags', userId, organizationSlug],
    queryFn: () => api.tags(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const [optimisticTags, setOptimisticTags] = useState<string[] | null>(null);
  const setTags = useMutation({
    mutationFn: (tagIds: string[]) =>
      api.setSkillTags(organizationSlug, initial.slug, tagIds, editor.record.version),
    onSuccess: editor.acknowledgeSavedRecord,
    onSettled: () => setOptimisticTags(null),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <>
      <h1>{editor.content.name || t(($) => $.newSkill)}</h1>
      <FrameworkActions
        maintain={maintain}
        hasDraft={editor.record.draft !== null}
        dirty={editor.dirty}
        pending={editor.pending || setTags.isPending}
        saveError={editor.save.error}
        error={editor.error ?? setTags.error}
        publish={() => editor.publish.mutate()}
        revise={() => editor.revise.mutate()}
        retry={editor.retry}
        reload={() => editor.reload.mutate()}
      />
      <RevisionSelector
        revisions={editor.record.publishedRevisions}
        onChange={onSelectRevision}
        disabled={editor.dirty || editor.pending || setTags.isPending}
      />
      <Card>
        <CardContent className="grid gap-5 p-4 sm:p-6">
          <editor.form.Field name="content.name">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.name)}
                maxLength={200}
                disabled={!editor.editable || setTags.isPending}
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
                disabled={!editor.editable || setTags.isPending}
              />
            )}
          </editor.form.Field>
          <editor.form.Field name="content.sourceText">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.source)}
                description={t(($) => $.sourceHelp)}
                rows={7}
                disabled={!editor.editable || setTags.isPending}
              />
            )}
          </editor.form.Field>
        </CardContent>
      </Card>
      <section className="space-y-3">
        <h2>{t(($) => $.tagsForSkill)}</h2>
        <ErrorMessage error={tags.error} />
        <TagChoices
          tags={tags.data ?? []}
          selected={optimisticTags ?? editor.record.tagIds}
          disabled={!maintain || editor.dirty || editor.pending || setTags.isPending}
          onChange={(ids) => {
            setOptimisticTags(ids);
            setTags.mutate(ids);
          }}
        />
      </section>
      <SkillRubric
        levels={editor.content.levels}
        update={(levels) => editor.update({ ...editor.content, levels })}
        editable={editor.editable && !setTags.isPending}
      />
      <FrameworkHistory
        organizationSlug={organizationSlug}
        queryKey={['growth-skill-history', userId, organizationSlug, initial.slug]}
        load={(page, size) => api.skillHistory(organizationSlug, initial.slug, page, size)}
      />
    </>
  );
}

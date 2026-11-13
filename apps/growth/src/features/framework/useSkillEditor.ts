import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useRevisionEditor } from '@umbrine/ui/hooks/use-revision-editor';
import { api, type Skill, type SkillContent } from './api';
export function useSkillEditor(
  organizationSlug: string,
  initial: Skill,
  maintain: boolean,
  userId: string,
) {
  const client = useQueryClient();
  const editor = useRevisionEditor({
    initial,
    editable: maintain && !initial.isArchived && initial.draft !== null,
    queryKey: ['growth-skill', userId, organizationSlug, initial.slug],
    historyKey: ['growth-skill-history', userId, organizationSlug, initial.slug],
    valuesOf: (record: Skill) => ({ content: (record.draft ?? record.published!).content }),
    saveRecord: (values, record) =>
      api.saveSkill(organizationSlug, record.slug, values.content, record.version),
    loadRecord: () => api.skill(organizationSlug, initial.slug),
    publishRecord: (record) => api.publishSkill(organizationSlug, record.slug, record.version),
    reviseRecord: (record) => api.reviseSkill(organizationSlug, record.slug, record.version),
    onSaved: () =>
      client.invalidateQueries({ queryKey: ['growth-skills', userId, organizationSlug] }),
  });
  const tags = useQuery({
    queryKey: ['growth-tags', userId, organizationSlug],
    queryFn: () => api.tags(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const [optimisticTags, setOptimisticTags] = useState<string[] | null>(null);
  const setTags = useMutation({
    mutationFn: (ids: string[]) =>
      api.setSkillTags(organizationSlug, editor.record.slug, ids, editor.record.version),
    onSuccess: editor.acknowledgeSavedRecord,
    onSettled: () => setOptimisticTags(null),
    meta: { errorDisplay: 'inline' },
  });
  return {
    ...editor,
    tags,
    selectedTags: optimisticTags ?? editor.record.tagIds,
    setTags: (ids: string[]) => {
      setOptimisticTags(ids);
      setTags.mutate(ids);
    },
    pending: editor.pending || setTags.isPending,
    editable: editor.editable && !setTags.isPending,
    error: editor.error ?? setTags.error,

    content: editor.values.content,
    update: (content: SkillContent) => editor.form.setFieldValue('content', content),
  };
}
export type SkillEditorState = ReturnType<typeof useSkillEditor>;

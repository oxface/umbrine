import { useQueryClient } from '@tanstack/react-query';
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
    editable: maintain && initial.draft !== null,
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
  return {
    ...editor,
    content: editor.values.content,
    update: (content: SkillContent) => editor.form.setFieldValue('content', content),
  };
}
export type SkillEditorState = ReturnType<typeof useSkillEditor>;

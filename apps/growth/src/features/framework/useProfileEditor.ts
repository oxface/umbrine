import { useQueryClient } from '@tanstack/react-query';
import { useRevisionEditor } from '@umbrine/ui/hooks/use-revision-editor';
import { api, type Profile, type ProfileContent } from './api';
export function useProfileEditor(
  organizationSlug: string,
  initial: Profile,
  maintain: boolean,
  userId: string,
) {
  const client = useQueryClient();
  const editor = useRevisionEditor({
    initial,
    editable: maintain && initial.draft !== null,
    queryKey: ['growth-profile', userId, organizationSlug, initial.slug],
    historyKey: ['growth-profile-history', userId, organizationSlug, initial.slug],
    valuesOf: (record: Profile) => ({ content: (record.draft ?? record.published!).content }),
    saveRecord: (values, record) =>
      api.saveProfile(organizationSlug, record.slug, values.content, record.version),
    loadRecord: () => api.profile(organizationSlug, initial.slug),
    publishRecord: (record) => api.publishProfile(organizationSlug, record.slug, record.version),
    reviseRecord: (record) => api.reviseProfile(organizationSlug, record.slug, record.version),
    onSaved: () =>
      client.invalidateQueries({ queryKey: ['growth-profiles', userId, organizationSlug] }),
  });
  return {
    ...editor,
    content: editor.values.content,
    update: (content: ProfileContent) => editor.form.setFieldValue('content', content),
  };
}

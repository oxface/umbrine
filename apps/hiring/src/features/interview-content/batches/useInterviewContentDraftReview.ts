import { useState } from 'react';
import { useQueries, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { api, type Batch, type ContentItem } from '../api';

export function useInterviewContentDraftReview(organizationSlug: string, batch: Batch) {
  const account = useAccount();
  const client = useQueryClient();
  const [selected, setSelected] = useState<ContentItem[]>([]);
  const [failures, setFailures] = useState<Record<string, Error | undefined>>({});
  const key = (slug: string) => ['interview-content', account.user.id, organizationSlug, slug];
  const queries = useQueries({
    queries: batch.createdDrafts.map((draft) => ({
      queryKey: key(draft.slug),
      queryFn: () => api.get(organizationSlug, draft.slug),
      meta: { errorDisplay: 'inline' as const },
    })),
  });
  const drafts = queries.flatMap((query) =>
    query.data?.draft && !query.data.isArchived && !query.error ? [query.data] : [],
  );
  const sameSnapshot = (left: ContentItem, right: ContentItem) =>
    left.slug === right.slug &&
    String(left.version) === String(right.version) &&
    left.sourceVersion === right.sourceVersion;
  // A focus/cache refresh can update a draft after selection. Require selection again for that exact snapshot.
  const reviewed = selected.filter((snapshot) =>
    drafts.some((draft) => sameSnapshot(snapshot, draft)),
  );
  const isSelected = (record: ContentItem) =>
    reviewed.some((snapshot) => sameSnapshot(snapshot, record));
  const select = (record: ContentItem, checked: boolean) =>
    setSelected((current) => [
      ...current.filter((snapshot) => snapshot.slug !== record.slug),
      ...(checked ? [record] : []),
    ]);
  const publish = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: async (reviewed: ContentItem[]) => {
      const results: { slug: string; error?: Error; record?: ContentItem }[] = [];
      // Each question keeps its own publication transaction. Use the reviewed versions, never fetch-and-publish newer edits.
      for (const draft of reviewed) {
        try {
          results.push({
            slug: draft.slug,
            record: await api.publish(
              organizationSlug,
              draft.slug,
              draft.version,
              draft.sourceVersion,
            ),
          });
        } catch (error) {
          results.push({
            slug: draft.slug,
            error: error instanceof Error ? error : new Error(String(error)),
          });
        }
      }
      return results;
    },
    onSuccess: async (results) => {
      const errors: Record<string, Error | undefined> = {};
      for (const result of results) {
        if (result.record) {
          await client.cancelQueries({ queryKey: key(result.slug) });
          client.setQueryData(key(result.slug), result.record);
        } else errors[result.slug] = result.error;
      }
      setFailures(errors);
      setSelected([]);
      await Promise.all([
        client.invalidateQueries({
          queryKey: ['interview-content-list', account.user.id, organizationSlug],
        }),
        ...results
          .filter((result) => result.record)
          .map((result) =>
            client.invalidateQueries({
              queryKey: [
                'interview-content-history',
                account.user.id,
                organizationSlug,
                result.slug,
              ],
            }),
          ),
      ]);
    },
  });
  useUnsavedChanges(publish.isPending);
  return {
    queries,
    failures,
    drafts,
    publish,
    isSelected,
    select,
    selectAll: () => setSelected(drafts),
    publishSelected: () => publish.mutate(reviewed),
    canPublish: reviewed.length > 0,
    reload: (index: number) => {
      const slug = batch.createdDrafts[index]!.slug;
      setSelected((current) => current.filter((snapshot) => snapshot.slug !== slug));
      setFailures((current) => ({ ...current, [slug]: undefined }));
      void queries[index]!.refetch();
    },
  };
}

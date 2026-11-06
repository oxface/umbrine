import { Link } from '@tanstack/react-router';
import type { ContentItem } from '../api';
import { PublishedRevisions } from '../../../shared/revisions/PublishedRevisions';

export function InterviewContentRevisions({
  organizationSlug,
  record,
  fromCriterion,
}: {
  organizationSlug: string;
  record: ContentItem;
  fromCriterion?: string;
}) {
  return (
    <PublishedRevisions
      revisions={record.publishedRevisions}
      link={(revision) => (
        <Link
          to="/organizations/$organizationSlug/interview-content/$itemSlug/revisions/$revisionNumber"
          search={{ fromCriterion }}
          params={{
            organizationSlug,
            itemSlug: record.slug,
            revisionNumber: String(revision.number),
          }}
        />
      )}
    />
  );
}

import { Link } from '@tanstack/react-router';
import type { Criterion } from '../api';
import { PublishedRevisions } from '../../../shared/revisions/PublishedRevisions';

export function CriterionRevisions({
  organizationSlug,
  record,
}: {
  organizationSlug: string;
  record: Criterion;
}) {
  return (
    <PublishedRevisions
      revisions={record.publishedRevisions}
      link={(revision) => (
        <Link
          to="/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber"
          params={{
            organizationSlug,
            criterionSlug: record.slug,
            revisionNumber: String(revision.number),
          }}
        />
      )}
    />
  );
}

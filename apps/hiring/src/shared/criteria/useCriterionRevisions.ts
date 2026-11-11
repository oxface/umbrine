import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { api } from '@/features/criteria/api';
import { useRevisionLabel } from '../revisions/useRevisionLabel';

export function useCriterionRevisions(organizationSlug: string, criterionSlug?: string) {
  const account = useAccount();
  const revisionLabel = useRevisionLabel();
  const query = useQuery({
    queryKey: ['criterion', account.user.id, organizationSlug, criterionSlug],
    queryFn: () => api.get(organizationSlug, criterionSlug!),
    enabled: !!criterionSlug,
    meta: { errorDisplay: 'inline' },
  });
  const detail = query.data;
  const revisions = [detail?.draft, ...(detail?.publishedRevisions ?? [])].filter(
    (revision) => revision !== null && revision !== undefined,
  );
  const options = revisions.map((revision) => ({
    value: String(revision.number),
    label: revisionLabel(
      revision.number,
      revision.number === detail?.draft?.number,
      revision.number === detail?.draft?.number
        ? detail?.draftUpdatedAt
        : detail?.publishedRevisions.find((item) => item.number === revision.number)?.publishedAt,
    ),
  }));
  return { query, options };
}

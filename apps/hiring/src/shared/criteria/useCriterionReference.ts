import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { api } from '@/features/criteria/api';
import { useCriterionRevisions } from './useCriterionRevisions';

// Own coordinated reads of the selected snapshot and available revisions. Never follow a newer publication implicitly.
export function useCriterionReference(
  organizationSlug: string,
  reference: { criterionSlug: string; revision: number | string },
) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const revisions = useCriterionRevisions(organizationSlug, reference.criterionSlug);
  const query = useQuery({
    queryKey: [
      'criterion-revision',
      account.user.id,
      organizationSlug,
      reference.criterionSlug,
      String(reference.revision),
    ],
    queryFn: () =>
      api.getRevision(organizationSlug, reference.criterionSlug, Number(reference.revision)),
    refetchInterval: (query) => (query.state.data?.isPublished === false ? 10000 : false),
    meta: { errorDisplay: 'inline' },
  });
  return {
    query,
    detailQuery: revisions.query,
    options: revisions.options.length
      ? revisions.options
      : [
          {
            value: String(reference.revision),
            label: t(($) => $['revision'], { number: reference.revision }),
          },
        ],
    name: query.data?.content.name || t(($) => $['untitled']),
    levels: query.data?.content.levels ?? [],
  };
}

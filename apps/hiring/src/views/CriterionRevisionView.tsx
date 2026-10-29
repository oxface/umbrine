import { Link, useParams } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { api } from '../api';
import { CriterionPreview } from '../components/CriterionPreview';

export function CriterionRevisionView() {
  const { organizationSlug, criterionSlug, revisionNumber } = useParams({
    from: '/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber',
  });
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const query = useQuery({
    queryKey: [
      'criterion-revision',
      account.user.id,
      organizationSlug,
      criterionSlug,
      revisionNumber,
    ],
    queryFn: () => api.revision(organizationSlug, criterionSlug, Number(revisionNumber)),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-5">
      <Link
        to="/organizations/$organizationSlug/criteria/$criterionSlug"
        params={{ organizationSlug, criterionSlug }}
      >
        {t(($) => $['backToCurrent'])}
      </Link>
      <h1>{t(($) => $['historicalRevision'], { number: revisionNumber })}</h1>
      <QueryContent state={query} loading={t(($) => $['loadingCriterion'])}>
        {(revision) => (
          <Card>
            <CardContent>
              <CriterionPreview content={revision.content} context={revision.context} />
            </CardContent>
          </Card>
        )}
      </QueryContent>
    </div>
  );
}

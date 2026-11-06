import { Link, Navigate } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { api } from '../api';
import { InterviewContentCriterion } from '../editor/InterviewContentCriterion';
import { InterviewContentPreview } from '../InterviewContentPreview';

export function InterviewContentRevisionView({
  organizationSlug,
  itemSlug,
  revisionNumber,
  fromCriterion,
}: {
  organizationSlug: string;
  itemSlug: string;
  revisionNumber: string;
  fromCriterion?: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const query = useQuery({
    queryKey: ['criterion-revision', account.user.id, organizationSlug, itemSlug, revisionNumber],
    queryFn: () => api.getRevision(organizationSlug, itemSlug, Number(revisionNumber)),
    meta: { errorDisplay: 'inline' },
  });
  if (query.isSuccess && !query.isFetching && query.data.isPublished === false)
    return (
      <Navigate
        to="/organizations/$organizationSlug/interview-content/$itemSlug"
        params={{ organizationSlug, itemSlug }}
        search={{ fromCriterion }}
        replace
      />
    );

  return (
    <div className="space-y-5">
      <Link
        to="/organizations/$organizationSlug/interview-content/$itemSlug"
        params={{ organizationSlug, itemSlug }}
        search={{ fromCriterion }}
      >
        {t(($) => $['content.backToCurrent'])}
      </Link>
      {query.data && (
        <h1>
          {query.data.isPublished
            ? t(($) => $['historicalRevision'], { number: revisionNumber })
            : t(($) => $['draftRevision'], { number: revisionNumber })}
        </h1>
      )}
      <QueryContent state={query} loading={t(($) => $['content.loading'])}>
        {(revision) => (
          <Card>
            <CardContent className="grid gap-6">
              <InterviewContentPreview content={revision.content.text} context={revision.context} />
              <p className="m-0 text-sm">{t(($) => $[`content.kind.${revision.content.kind}`])}</p>
              <section className="grid gap-4" aria-label={t(($) => $['content.criteria'])}>
                <h2 className="m-0 text-base font-semibold">{t(($) => $['content.criteria'])}</h2>
                {revision.content.criteria.map((reference) => (
                  <InterviewContentCriterion
                    key={reference.criterionSlug}
                    organizationSlug={organizationSlug}
                    reference={reference}
                    disabled
                  />
                ))}
              </section>
            </CardContent>
          </Card>
        )}
      </QueryContent>
    </div>
  );
}

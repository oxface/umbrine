import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { CriterionPreview } from '../../criteria/CriterionPreview';
import { openingTypesApi } from '../api';

export function OpeningTypeRevisionView({
  organizationSlug,
  openingTypeSlug,
  revisionNumber,
}: {
  organizationSlug: string;
  openingTypeSlug: string;
  revisionNumber: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const query = useQuery({
    queryKey: [
      'opening-type-revision',
      account.user.id,
      organizationSlug,
      openingTypeSlug,
      revisionNumber,
    ],
    queryFn: () =>
      openingTypesApi.getRevision(organizationSlug, openingTypeSlug, Number(revisionNumber)),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/opening-types/$openingTypeSlug"
        params={{ organizationSlug, openingTypeSlug }}
      >
        {t(($) => $['types.back'])}
      </Link>
      <h1 className="m-0">
        {query.data?.isPublished === false
          ? t(($) => $['draftRevision'], { number: revisionNumber })
          : t(($) => $['historicalRevision'], { number: revisionNumber })}
      </h1>
      <QueryContent state={query} loading={t(($) => $['types.loadingRecord'])}>
        {(revision) => (
          <Card>
            <CardContent className="grid min-w-0 gap-6">
              <h2 className="m-0 wrap-break-word">{revision.content.name}</h2>
              <p className="m-0 whitespace-pre-wrap wrap-break-word">
                {revision.content.description}
              </p>
              {revision.content.backgroundNotes && (
                <section>
                  <h3 className="text-sm font-medium">{t(($) => $['context'])}</h3>
                  <p className="whitespace-pre-wrap wrap-break-word">
                    {revision.content.backgroundNotes}
                  </p>
                </section>
              )}
              <h3 className="m-0 text-base font-semibold">{t(($) => $['types.scope'])}</h3>
              {revision.criteria.map((item) => (
                <section
                  key={item.criterionSlug}
                  className="grid min-w-0 gap-4 rounded-lg border border-border p-4"
                >
                  <Link
                    to="/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber"
                    params={{
                      organizationSlug,
                      criterionSlug: item.criterionSlug,
                      revisionNumber: String(item.revision),
                    }}
                    className="text-sm underline underline-offset-4"
                  >
                    {t(($) => $['revision'], { number: item.revision })}
                  </Link>
                  <CriterionPreview content={item.content} />
                </section>
              ))}
            </CardContent>
          </Card>
        )}
      </QueryContent>
    </div>
  );
}

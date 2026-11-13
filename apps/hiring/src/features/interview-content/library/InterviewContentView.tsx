import { ListChecksIcon } from 'lucide-react';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { LibraryCollection } from '@/shared/library/LibraryCollection';
import { useInterviewContentCriteria } from './useInterviewContentCriteria';

export function InterviewContentView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const { query, collection } = useInterviewContentCriteria(organizationSlug);
  return (
    <div className="grid min-w-0 gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="mb-2">{t(($) => $['content.title'])}</h1>
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['content.browseCriteria'])}
          </p>
        </div>
        <div className="flex flex-wrap gap-3">
          <Button
            nativeButton={false}
            variant="outline"
            render={
              <Link
                to="/organizations/$organizationSlug/interview-content/all"
                params={{ organizationSlug }}
              />
            }
          >
            <ListChecksIcon aria-hidden="true" />
            {t(($) => $['content.allContent'])}
          </Button>
          <Button
            nativeButton={false}
            variant="outline"
            render={
              <Link
                to="/organizations/$organizationSlug/interview-content/exclusions"
                params={{ organizationSlug }}
              />
            }
          >
            <ListChecksIcon aria-hidden="true" />
            {t(($) => $['content.exclusions'])}
          </Button>
        </div>
      </div>
      <ErrorMessage error={query.error} />
      <LibraryCollection
        collection={collection}
        query={query}
        labels={{
          title: t(($) => $['content.criteria']),
          description: t(($) => $['content.browseCriteria']),
          search: t(($) => $['search']),
          loading: t(($) => $['openingCriteria']),
          empty: t(($) => $['noCriteria']),
        }}
        recordLink={(record) => (
          <Link
            to="/organizations/$organizationSlug/interview-content/criteria/$criterionSlug"
            params={{ organizationSlug, criterionSlug: record.slug }}
          />
        )}
      />
    </div>
  );
}

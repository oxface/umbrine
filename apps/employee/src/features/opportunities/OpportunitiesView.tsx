import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { opportunitiesApi } from './api';
import { OpportunityCard } from './OpportunityCard';

export function OpportunitiesView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const { user } = useAccount();
  const queryKey = ['employee-opportunities', user.id, organizationSlug] as const;
  const opportunities = useQuery({
    queryKey,
    queryFn: () => opportunitiesApi.list(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <PageLayout>
      <h1 className="m-0">{t(($) => $.employeeOpportunities)}</h1>
      <QueryContent state={opportunities} loading={t(($) => $.employeeOpportunitiesLoading)}>
        {(items) =>
          items.length === 0 ? (
            <p className="m-0 text-muted-foreground">{t(($) => $.employeeOpportunitiesEmpty)}</p>
          ) : (
            <div className="grid w-full max-w-4xl gap-4">
              {items.map((item) => (
                <OpportunityCard
                  key={item.id}
                  item={item}
                  organizationSlug={organizationSlug}
                  refresh={() => opportunities.refetch()}
                />
              ))}
            </div>
          )
        }
      </QueryContent>
    </PageLayout>
  );
}

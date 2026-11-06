import { PreparationMaterialHandoff } from './PreparationMaterialHandoff';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { api as criteriaApi } from '@/features/criteria/api';
import { InterviewContentLibraryView } from './InterviewContentLibraryView';
import { InterviewContentExclusionsView } from './InterviewContentExclusionsView';
import { InterviewContentBatchAssistant } from '../batches/InterviewContentBatchAssistant';

export function CriterionInterviewContentView({
  organizationSlug,
  criterionSlug,
  fromCase,
  sectionKey,
}: {
  organizationSlug: string;
  criterionSlug: string;
  fromCase?: string;
  sectionKey?: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['criterion', account.user.id, organizationSlug, criterionSlug],
    queryFn: () => criteriaApi.get(organizationSlug, criterionSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/interview-content"
        params={{ organizationSlug }}
        className="text-sm text-muted-foreground"
      >
        ← {t(($) => $['content.title'])}
      </Link>
      <QueryContent state={query} loading={t(($) => $['content.loading'])}>
        {(criterion) => (
          <>
            <h1>
              {(criterion.draft ?? criterion.published)?.content.name || t(($) => $['untitled'])}
            </h1>
            {fromCase && sectionKey && (
              <div className="grid gap-3 rounded-lg border border-border bg-muted p-4">
                <Link
                  className="text-sm underline"
                  to="/organizations/$organizationSlug/considerations/$considerationSlug"
                  params={{ organizationSlug, considerationSlug: fromCase }}
                  search={{ tab: 'preparation' }}
                >
                  ← {t(($) => $['materialHandoff.return'])}
                </Link>
                <p className="m-0 text-sm">{t(($) => $['materialHandoff.reviewFirst'])}</p>
              </div>
            )}
            <RecordTabs
              keepMounted
              label={t(($) => $['content.title'])}
              items={[
                {
                  value: 'library',
                  label: t(($) => $['content.library']),
                  content: (
                    <InterviewContentLibraryView
                      organizationSlug={organizationSlug}
                      criterionSlug={criterionSlug}
                    />
                  ),
                },
                ...(permissions.canMaintainContent
                  ? [
                      {
                        value: 'assistant',
                        label: t(($) => $['content.batch']),
                        content:
                          fromCase && sectionKey ? (
                            <PreparationMaterialHandoff
                              organizationSlug={organizationSlug}
                              criterionSlug={criterionSlug}
                              fromCase={fromCase}
                              sectionKey={sectionKey}
                            />
                          ) : (
                            <InterviewContentBatchAssistant
                              organizationSlug={organizationSlug}
                              criterionSlug={criterionSlug}
                            />
                          ),
                      },
                    ]
                  : []),
                {
                  value: 'exclusions',
                  label: t(($) => $['content.exclusions']),
                  content: (
                    <InterviewContentExclusionsView
                      organizationSlug={organizationSlug}
                      criterionSlug={criterionSlug}
                    />
                  ),
                },
              ]}
            />
          </>
        )}
      </QueryContent>
    </div>
  );
}
